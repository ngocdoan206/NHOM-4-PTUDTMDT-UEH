// Trang Giới thiệu: video "Một buổi spa ở PawCare" với nút phát lớn và các bước bấm để tua
(function () {
  'use strict';

  var video = document.getElementById('about-video');
  if (!video) return;

  var playBtn = document.querySelector('[data-video-play]');
  var chips = Array.prototype.slice.call(document.querySelectorAll('[data-time]'));

  // Đánh dấu bước đang xem
  function danhDau(active) {
    chips.forEach(function (chip) {
      var on = chip === active;
      chip.classList.toggle('is-current', on);
      if (on) {
        chip.setAttribute('aria-current', 'true');
      } else {
        chip.removeAttribute('aria-current');
      }
    });
  }

  // Bản YouTube (cấu hình Media:IntroVideoYouTubeId): chưa bấm thì không tải gì từ YouTube.
  // Bấm nút phát hoặc một bước thì chèn iframe (hoặc đổi địa chỉ) bắt đầu từ giây tương ứng.
  var maYouTube = video.getAttribute('data-youtube');
  if (maYouTube) {
    var moYouTube = function (giay) {
      var khung = video.querySelector('iframe');
      if (!khung) {
        khung = document.createElement('iframe');
        khung.title = 'Video giới thiệu PawCare';
        khung.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
        khung.allowFullscreen = true;
        khung.referrerPolicy = 'strict-origin-when-cross-origin';
        video.textContent = '';
        video.appendChild(khung);
      }
      khung.src = 'https://www.youtube-nocookie.com/embed/' + encodeURIComponent(maYouTube) +
        '?autoplay=1&rel=0&start=' + Math.floor(giay);
      if (playBtn) playBtn.classList.add('is-hidden');
    };
    if (playBtn) playBtn.addEventListener('click', function () { moYouTube(0); });
    chips.forEach(function (chip) {
      chip.addEventListener('click', function () {
        moYouTube(Number(chip.getAttribute('data-time')));
        danhDau(chip);
      });
    });
    return;
  }

  function hidePlay() {
    if (playBtn) playBtn.classList.add('is-hidden');
  }

  function showPlay() {
    if (playBtn) playBtn.classList.remove('is-hidden');
  }

  // Nút phát lớn giữa video
  if (playBtn) {
    playBtn.addEventListener('click', function () {
      video.play().catch(function () {});
      hidePlay();
    });
  }

  // Ẩn nút khi video đang phát (kể cả phát bằng thanh điều khiển), hiện lại khi xem hết
  video.addEventListener('play', hidePlay);
  video.addEventListener('ended', showPlay);

  // Bấm một bước: tua đến đúng cảnh đó và phát
  chips.forEach(function (chip) {
    chip.addEventListener('click', function () {
      var giay = Number(chip.getAttribute('data-time'));
      video.currentTime = giay;
      // preload="none": video chưa tải gì, đặt lại mốc sau khi có thông tin video cho chắc
      if (video.readyState === 0) {
        video.addEventListener('loadedmetadata', function () { video.currentTime = giay; }, { once: true });
      }
      video.play().catch(function () {});
    });
  });

  // Đánh dấu bước đang xem: bước có mốc thời gian lớn nhất mà không vượt quá thời điểm hiện tại.
  // timeupdate chạy khoảng 4 lần/giây: chỉ sửa DOM khi bước đang xem thực sự đổi.
  var activePrev;
  video.addEventListener('timeupdate', function () {
    var t = video.currentTime;
    var active = null;

    chips.forEach(function (chip) {
      var time = Number(chip.getAttribute('data-time'));
      if (time <= t && (!active || time > Number(active.getAttribute('data-time')))) {
        active = chip;
      }
    });

    if (active === activePrev) return;
    activePrev = active;
    danhDau(active);
  });
})();
