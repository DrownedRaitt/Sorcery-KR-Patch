(() => {
  'use strict';

  const one = (selector, scope = document) => scope.querySelector(selector);
  const all = (selector, scope = document) => Array.from(scope.querySelectorAll(selector));
  const plain = e => !e.metaKey && !e.ctrlKey && !e.shiftKey && !e.altKey && e.button === 0;
  const mod = (n, length) => (n + length) % length;
  const useDialogs = typeof HTMLDialogElement !== 'undefined' && 'showModal' in HTMLDialogElement.prototype;
  const links = all('a[href^="#"]');
  const nav = one('#nav');
  const menu = one('.menu');
  const guides = all('#guides > section');
  const cards = all('.film');
  const games = all('.clip');
  const cinema = one('#cinema');
  const player = one('#player');
  const neighbors = one('#neighbors');
  const status = one('#playback-status');
  const previewMode = matchMedia('(any-hover: hover) and (any-pointer: fine) and (prefers-reduced-motion: no-preference)');
  const connection = navigator.connection;
  let active = null;
  let pending = null;
  let startup = 0;
  let running = null;
  let session = 0;
  let previous = null;
  let returning = false;

  function setMenu(open) {
    nav.classList.toggle('open', open);
    menu.setAttribute('aria-expanded', String(open));
    menu.setAttribute('aria-label', open ? '목차 닫기' : '목차 열기');
  }
  nav.classList.add('enhanced');
  menu.hidden = false;
  menu.addEventListener('click', () => setMenu(!nav.classList.contains('open')));
  document.addEventListener('click', e => {
    if (!menu.contains(e.target)) setMenu(false);
  });
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && nav.classList.contains('open')) {
      setMenu(false);
      menu.focus();
    }
  });
  document.addEventListener('focusin', e => {
    if (!nav.contains(e.target) && !menu.contains(e.target)) setMenu(false);
  });
  matchMedia('(max-width:780px)').addEventListener('change', () => setMenu(false));

  // Keep the last platform when opening the installation guide again.
  const tabs = all('[data-platform]');
  let selectedPlatform='pc';
  function switchPlatform(device) {
    const name = device === 'mobile' ? 'mobile' : 'pc';
    selectedPlatform=name;
    for (const tab of tabs) tab.setAttribute('aria-pressed',String(tab.dataset.platform===name));
    for (const panel of all('[data-instructions]')) panel.hidden=panel.dataset.instructions!==name;
  }
  for (const tab of tabs) tab.addEventListener('click',()=>{
    switchPlatform(tab.dataset.platform);
    if(location.hash!=='#'+tab.dataset.platform) history.replaceState(null,'','#'+tab.dataset.platform);
  });
  switchPlatform('pc');


  // Internal links keep their original hashes, including links to individual FAQ answers.
  const guideLinks = links.filter(a => guides.some(g => a.hash === '#' + g.id));
  function setGuide(section) {
    guides.forEach(g => { g.hidden = g !== section; });
    for (const a of guideLinks) {
      const on = section && a.hash === '#' + section.id;
      if (a.closest('.quick')) {
        a.setAttribute('aria-controls', a.hash.slice(1));
        a.setAttribute('aria-expanded', String(Boolean(on)));
      } else if (on) a.setAttribute('aria-current','location');
      else a.removeAttribute('aria-current');
    }
  }
  function followHash(initial = false) {
    const hash = location.hash.slice(1);
    const target = document.getElementById(hash);
    const section = target?.closest('#guides > section');
    if (section?.id === 'install') switchPlatform(target.closest('[data-instructions]')?.dataset.instructions || selectedPlatform);
    setGuide(section);
    if (!target) return;
    let point = target;
    if (section) {
      const detail = target.closest('details');
      if (detail) detail.open = true;
      if (section === target || target.matches('[data-instructions]')) point = one('#guide');
      if (detail && target!==detail) point=detail;
      if (!initial) (detail ? one('summary',detail) : section).focus({preventScroll:true});
    } else if (target.id === 'guide' && !initial) {
      one('.quick a').focus({preventScroll:true});
    }
    point.scrollIntoView({block:'start', behavior:initial ? 'instant' : 'auto'});
  }
  for (const a of links) a.addEventListener('click', e => {
    if (!plain(e) || e.defaultPrevented) return;
    if (a.dataset.modal && useDialogs) return;
    const target = document.getElementById(a.hash.slice(1));
    if (!target) return;
    if (a.closest('dialog')?.open) dismiss(a.closest('dialog'));
    if (target.closest('#install')) switchPlatform(target.closest('[data-instructions]')?.dataset.instructions || selectedPlatform);
    setMenu(false);
    if (a.closest('.quick') && !target.hidden) {
      e.preventDefault();
      if (location.hash === '#guide') followHash();
      else location.hash = 'guide';
    } else if (location.hash === a.hash) {
      e.preventDefault();
      followHash();
    } else if (target.closest('#guides')) {
      setGuide(target.closest('#guides > section'));
    }
  });
  addEventListener('hashchange', () => followHash());
  followHash(true);

  // Keep the original copy controls. With no clipboard permission, select the text.
  const notice = one('#notice');
  let timer;
  function notify(message) {
    clearTimeout(timer);
    notice.textContent = message;
    notice.hidden = false;
    timer = setTimeout(() => { notice.hidden = true; }, 3000);
  }
  for (const button of all('button[data-copy]')) {
    const value = document.getElementById(button.dataset.copy);
    if (!value) continue;
    button.hidden = false;
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(value.textContent);
        notify((value.id === 'hash' ? 'ZIP 검증값을' : '저장 경로를') + ' 복사했습니다.');
      } catch {
        const range = document.createRange();
        range.selectNodeContents(value);
        const selection = window.getSelection();
        selection.removeAllRanges();
        selection.addRange(range);
        notify('선택한 내용을 직접 복사해 주세요.');
      }
    });
  }

  // All films are ordinary MP4 links too, so they still open without dialog support.
  if (!useDialogs) return;
  function show(dialog, from) {
    previous = from;
    cancelPreview();
    setMenu(false);
    dialog.showModal();
    one('[data-close]', dialog).focus({preventScroll:true});
  }
  function dismiss(dialog) {
    if (!dialog.open) return;
    if (dialog === cinema) {
      ++session;
      running = null;
      player.pause();
      player.removeAttribute('src');
      player.load();
      one('#media-link').removeAttribute('href');
    }
    if (dialog.id === 'viewer') one('#viewer-img').removeAttribute('src');
    // A closing dialog can expose a card under a stationary pointer.
    returning = true;
    dialog.close();
    previous?.focus({preventScroll:true});
    previous = null;
    requestAnimationFrame(() => { returning = false; });
  }
  for (const dialog of all('dialog')) {
    one('[data-close]', dialog).addEventListener('click', () => dismiss(dialog));
    dialog.addEventListener('cancel', e => { e.preventDefault(); dismiss(dialog); });
    dialog.addEventListener('click', e => {
      if (e.target !== dialog) return;
      const r = dialog.getBoundingClientRect();
      if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) dismiss(dialog);
    });
  }
for (const link of all('[data-modal]')) {
    const dialog=document.getElementById(link.dataset.modal);
    link.setAttribute('aria-haspopup','dialog');
    link.setAttribute('aria-controls',dialog.id);
    link.addEventListener('click',e=>{
      if (!plain(e)) return;
      e.preventDefault();
      show(dialog,link);
    });
  }

  const installImage = one('.installer-art .zoom');
  installImage.setAttribute('aria-haspopup','dialog');
  installImage.addEventListener('click', e => {
    if (!plain(e)) return;
    e.preventDefault();
    one('#viewer-img').src = installImage.href;
    show(one('#viewer'), installImage);
  });

  function canPreview() {
    return previewMode.matches && !connection?.saveData &&
      !['slow-2g','2g'].includes(connection?.effectiveType);
  }
  function cancelPreview() {
    clearTimeout(startup);
    pending = null;
    if (!active) return;
    const {link, video, progress} = active;
    active = null;
    progress?.cancel();
    video.pause();
    link.classList.remove('running');
    // Abort outstanding network ranges, especially when moving rapidly across the grid.
    video.removeAttribute('src');
    video.load();
  }
  function updatePreviewMode() {
    // The connection can report new speed estimates while a film is playing.
    const enabled = canPreview();
    if (!enabled) cancelPreview();
    document.documentElement.classList.toggle('can-preview', enabled);
  }
  updatePreviewMode();
  previewMode.addEventListener('change', updatePreviewMode);
  connection?.addEventListener?.('change', updatePreviewMode);
  // Animate the thin progress rule on the compositor. No frame-by-frame JS in the playback path.
  function runProgress(job) {
    const {video, track} = job;
    if (!track.animate || !Number.isFinite(video.duration)) return;
    job.progress ??= track.animate([{transform:'scaleX(0)'},{transform:'scaleX(1)'}],
      {duration:video.duration*1000, iterations:Infinity});
    job.progress.currentTime = video.currentTime*1000;
    job.progress.play();
  }
  function startPreview(link) {
    if (!canPreview() || document.hidden || one('dialog[open]') || pending !== link) return;
    pending = null;
    const video = one('video', link);
    const job = {link, video, track:one('.track',link), progress:null};
    active = job;
    video.muted = true;
    video.src = link.dataset.preview;
    video.play().catch(() => { if (active === job) cancelPreview(); });
  }
  const visible = 'IntersectionObserver' in window ? new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting && (entry.target === active?.link || entry.target === pending)) cancelPreview();
    }
  }) : null;
  for (const link of cards) {
    const video = one('video', link);
    visible?.observe(link);
    link.addEventListener('pointerenter', e => {
      if (returning || e.pointerType !== 'mouse' || !canPreview() || one('dialog[open]')) return;
      cancelPreview();
      pending = link;
      startup = setTimeout(() => startPreview(link), 135);
    });
    for (const type of ['pointerleave','pointercancel']) link.addEventListener(type, () => {
      if (active?.link === link || pending === link) cancelPreview();
    });
    video.addEventListener('playing', () => {
      if (video !== active?.video || one('dialog[open]')) { video.pause(); return; }
      link.classList.add('running');
      runProgress(active);
    });
    video.addEventListener('waiting', () => { if (active?.video === video) active.progress?.pause(); });
    video.addEventListener('error', () => { if (video === active?.video) cancelPreview(); });
  }

  function playAt(at) {
    const job = ++session;
    status.hidden = true;
    player.currentTime = at;
    player.play().catch(error => {
      if (session === job && cinema.open && error.name !== 'AbortError') status.hidden = false;
    });
  }
  function play(link, at = 0) {
    const movie = link.href.split('#')[0];
    if (!cinema.open) show(cinema, link);
    running = link;
    one('#film-name').textContent = link.dataset.name;
    one('#film-caption').textContent = link.dataset.description || '';
    one('#media-link').href = movie;
    neighbors.hidden = !games.includes(link);
    cinema.classList.toggle('intro-only', neighbors.hidden);
    player.src = movie;
    playAt(at);
  }
  for (const link of cards) {
    link.setAttribute('aria-haspopup','dialog');
    link.addEventListener('click', e => {
      if (!plain(e)) return;
      e.preventDefault();
      const following = e.detail > 0 && active?.link === link && link.classList.contains('running');
      play(link, following ? active.video.currentTime : 0);
    });
  }
  function changeClip(step) {
    const i = games.indexOf(running);
    if (i !== -1) play(games[mod(i + step, games.length)]);
  }
  one('#restart').addEventListener('click', () => playAt(0));
  one('#back-clip').addEventListener('click', () => changeClip(-1));
  one('#next-clip').addEventListener('click', () => changeClip(1));
  player.addEventListener('playing', () => { status.hidden = true; });
  player.addEventListener('error', () => {
    if (cinema.open && player.hasAttribute('src')) status.hidden = false;
  });
  function sleepPlayers() { cancelPreview(); player.pause(); }
  document.addEventListener('visibilitychange', () => { if (document.hidden) sleepPlayers(); });
  window.addEventListener('pagehide', sleepPlayers);
})();
