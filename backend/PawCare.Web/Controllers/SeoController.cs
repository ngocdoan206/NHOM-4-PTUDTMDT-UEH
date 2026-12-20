using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// /robots.txt và /sitemap.xml do ứng dụng sinh. Chỉ liệt kê trang công khai; địa chỉ tuyệt đối lấy từ Site:BaseUrl.
public class SeoController(SiteSeo seo, ApplicationDbContext db) : Controller
{
    // Không liệt kê đường dẫn riêng tư: trang riêng tư đã có meta noindex, còn chặn bằng robots.txt
    // sẽ khiến công cụ tìm kiếm không đọc được thẻ noindex và lại làm lộ danh sách đường dẫn quản trị.
    [HttpGet("/robots.txt")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult Robots()
    {
        var sb = new StringBuilder();
        sb.Append("User-agent: *\nAllow: /\n");
        var sitemap = seo.Absolute("/sitemap.xml");
        if (sitemap != null) sb.Append("\nSitemap: ").Append(sitemap).Append('\n');
        return Content(sb.ToString(), "text/plain", Encoding.UTF8);
    }

    // Thiếu Site:BaseUrl thì trả 404, không đoán host
    [HttpGet("/sitemap.xml")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        if (seo.BaseUrl == null) return NotFound();

        var duongDan = new List<string> { "/", "/Products", "/LoTrinh", "/BaoGia", "/Home/About", "/FAQ" };
        duongDan.AddRange(TrangChinhSach.DanhSach.Select(t => "/ChinhSach/" + t.Slug));

        // Chỉ dịch vụ và sản phẩm đang bán (cùng điều kiện với trang chi tiết)
        var ids = await db.Products.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Id)
            .Select(p => p.Id).ToListAsync(cancellationToken);
        duongDan.AddRange(ids.Select(id => "/Products/Details/" + id));

        var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, Async = true }))
        {
            await w.WriteStartDocumentAsync();
            await w.WriteStartElementAsync(null, "urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
            foreach (var p in duongDan)
            {
                await w.WriteStartElementAsync(null, "url", null);
                await w.WriteElementStringAsync(null, "loc", null, seo.Absolute(p));
                await w.WriteEndElementAsync();
            }
            await w.WriteEndElementAsync();
            await w.WriteEndDocumentAsync();
        }
        return File(ms.ToArray(), "application/xml; charset=utf-8");
    }
}
