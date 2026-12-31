/**
 * FileShield.NET docs - small progressive enhancements
 * - Mobile nav toggle
 * - Header shadow on scroll
 * - Copy-to-clipboard buttons
 * - Back-to-top button
 */
(function () {
  'use strict';

  var header = document.getElementById('site-header');
  var toggle = document.getElementById('nav-toggle');
  var menu = document.getElementById('nav-menu');
  var backToTop = document.getElementById('back-to-top');

  // Header scroll state
  function onScroll() {
    var scrolled = window.scrollY > 10;
    if (header) header.classList.toggle('scrolled', scrolled);
    if (backToTop) backToTop.classList.toggle('visible', window.scrollY > 600);
  }
  window.addEventListener('scroll', onScroll, { passive: true });
  onScroll();

  // Mobile nav
  if (toggle && menu) {
    toggle.addEventListener('click', function () {
      var open = toggle.getAttribute('aria-expanded') === 'true';
      toggle.setAttribute('aria-expanded', String(!open));
      toggle.setAttribute('aria-label', open ? 'Open menu' : 'Close menu');
      menu.classList.toggle('open', !open);
    });

    // Close menu when a nav link is clicked
    menu.querySelectorAll('a[href^="#"]').forEach(function (link) {
      link.addEventListener('click', function () {
        toggle.setAttribute('aria-expanded', 'false');
        toggle.setAttribute('aria-label', 'Open menu');
        menu.classList.remove('open');
      });
    });

    // Close on Escape
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && toggle.getAttribute('aria-expanded') === 'true') {
        toggle.setAttribute('aria-expanded', 'false');
        toggle.setAttribute('aria-label', 'Open menu');
        menu.classList.remove('open');
        toggle.focus();
      }
    });

    // Reset menu state when resizing to desktop
    var mql = window.matchMedia('(min-width: 761px)');
    function handleResize(e) {
      if (e.matches) {
        toggle.setAttribute('aria-expanded', 'false');
        toggle.setAttribute('aria-label', 'Open menu');
        menu.classList.remove('open');
      }
    }
    if (mql.addEventListener) mql.addEventListener('change', handleResize);
    else if (mql.addListener) mql.addListener(handleResize);
  }

  // Copy buttons
  function copyText(text) {
    if (navigator.clipboard && navigator.clipboard.writeText) {
      return navigator.clipboard.writeText(text);
    }
    // Fallback
    return new Promise(function (resolve, reject) {
      var ta = document.createElement('textarea');
      ta.value = text;
      ta.style.position = 'fixed';
      ta.style.left = '-9999px';
      document.body.appendChild(ta);
      ta.select();
      try {
        document.execCommand('copy');
        resolve();
      } catch (err) {
        reject(err);
      }
      document.body.removeChild(ta);
    });
  }

  document.querySelectorAll('[data-copy]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var text = btn.getAttribute('data-copy');
      if (!text) return;
      copyText(text).then(function () {
        var label = btn.querySelector('span');
        var original = label ? label.textContent : null;
        btn.classList.add('copied');
        if (label) label.textContent = 'Copied!';
        setTimeout(function () {
          btn.classList.remove('copied');
          if (label && original) label.textContent = original;
        }, 1600);
      });
    });
  });

  // Back to top
  if (backToTop) {
    backToTop.addEventListener('click', function () {
      var prefersReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
      window.scrollTo({ top: 0, behavior: prefersReduced ? 'auto' : 'smooth' });
    });
  }
})();
