// Copy buttons for the donation addresses. The page works without this script.
(function () {
  var buttons = document.querySelectorAll('.copy');
  Array.prototype.forEach.call(buttons, function (b) {
    b.addEventListener('click', function () {
      var text = b.getAttribute('data-copy');
      var label = b.textContent;
      var done = function () {
        b.textContent = b.getAttribute('data-done');
        setTimeout(function () { b.textContent = label; }, 1800);
      };
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).then(done, function () {});
      } else {
        var t = document.createElement('textarea');
        t.value = text; document.body.appendChild(t); t.select();
        try { document.execCommand('copy'); done(); } catch (e) {}
        document.body.removeChild(t);
      }
    });
  });
})();

// Screenshots grow from where they are over a dimmed page. Click, Esc or the button closes them.
(function () {
  var shots = document.querySelectorAll('.shot');
  if (!shots.length || !window.HTMLDialogElement || !Element.prototype.animate) return;

  var root = document.documentElement;
  var calm = window.matchMedia('(prefers-reduced-motion: reduce)');
  var dialog, shade, pan, button, image, link, closing;

  function build() {
    dialog = document.createElement('dialog');
    dialog.className = 'zoom';
    dialog.innerHTML = '<div class="zoom-shade"></div><div class="zoom-pan"></div>' +
      '<button type="button" class="zoom-close"><svg width="20" height="20" viewBox="0 0 20 20" aria-hidden="true">' +
      '<path d="M3 3l14 14M17 3L3 17" fill="none" stroke="currentColor" stroke-width="2.5"/></svg></button>';
    shade = dialog.children[0];
    pan = dialog.children[1];
    button = dialog.children[2];
    pan.addEventListener('click', close);
    button.addEventListener('click', close);
    dialog.addEventListener('cancel', function (e) { e.preventDefault(); close(); });
    dialog.addEventListener('close', reset);   // also runs if the browser closes it on its own
    document.body.appendChild(dialog);
  }

  // Moves the large image exactly over the small one.
  function overThumb() {
    var from = link.querySelector('img').getBoundingClientRect(), to = image.getBoundingClientRect();
    return 'translate(' + (from.left - to.left) + 'px,' + (from.top - to.top) + 'px) scale(' + from.width / to.width + ')';
  }

  function play(opening) {
    var time = { duration: opening ? 280 : 220, easing: 'cubic-bezier(.2,.7,.2,1)', fill: 'both' };
    var way = function (frames) { return opening ? frames : frames.reverse(); };
    shade.animate(way([{ opacity: 0 }, { opacity: .9 }]), time);
    button.animate(way([{ opacity: 0 }, { opacity: 1 }]), time);
    return image.animate(way(calm.matches ? [{ opacity: 0 }, { opacity: 1 }]
      : [{ transform: overThumb() }, { transform: 'none' }]), time);
  }

  function open(a) {
    if (!dialog) build();
    if (dialog.open) return;
    link = a;
    closing = false;
    var small = a.querySelector('img');
    image = new Image(1200, 800);
    image.alt = small.alt;
    image.src = a.href;
    pan.replaceChildren(image);
    dialog.setAttribute('aria-label', small.alt);
    button.setAttribute('aria-label', a.getAttribute('data-close'));
    // Hiding the scroll bar must not shift the page.
    var bar = window.innerWidth - root.clientWidth;
    root.classList.add('zooming');
    if (bar > 0) root.style.paddingRight = bar + 'px';
    dialog.showModal();
    // If it doesn't fit (phones), start past the app's side menu.
    pan.scrollLeft = image.offsetWidth > pan.clientWidth ? image.offsetWidth * .2 : 0;
    if (!calm.matches) a.classList.add('is-open');
    play(true);
  }

  function close() {
    if (closing || !dialog.open) return;
    closing = true;
    play(false).onfinish = function () { dialog.close(); };
  }

  function reset() {
    root.classList.remove('zooming');
    root.style.paddingRight = '';
    link.classList.remove('is-open');
    link.focus({ preventScroll: true });
    pan.replaceChildren();
  }

  Array.prototype.forEach.call(shots, function (a) {
    a.setAttribute('aria-haspopup', 'dialog');
    a.addEventListener('click', function (e) {
      if (e.button || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;   // open in a new tab, as usual
      e.preventDefault();
      open(a);
    });
  });
})();
