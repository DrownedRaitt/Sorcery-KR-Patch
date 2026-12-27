(() => {
  'use strict';
  const one = (selector, root = document) => root.querySelector(selector);
  const all = (selector, root = document) => Array.from(root.querySelectorAll(selector));
  const mod = (n, size) => ((n % size) + size) % size;

  const nav = one('#nav');
  const menu = one('.menu');
  const setMenu = on => {
    nav.classList.toggle('open', on);
    menu.setAttribute('aria-expanded', String(on));
    menu.setAttribute('aria-label', on ? '목차 닫기' : '목차 열기');
  };
  menu.hidden = false;
  nav.classList.add('enhanced');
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

  const strip = one('.volume-nav');
  const tabs = all('a', strip);
  const panels = tabs.map(tab => document.getElementById(tab.hash.slice(1)));
  const select = index => {
    tabs.forEach((tab, i) => {
      const active = index === i;
      tab.setAttribute('aria-selected', String(active));
      tab.tabIndex = active ? 0 : -1;
      panels[i].hidden = !active;
    });
  };
  strip.setAttribute('role', 'tablist');
  tabs.forEach((tab, index) => {
    const panel = panels[index];
    tab.setAttribute('role', 'tab');
    tab.setAttribute('aria-controls', panel.id);
    panel.setAttribute('role', 'tabpanel');
    panel.setAttribute('aria-labelledby', tab.id);
    panel.tabIndex = 0;
    tab.addEventListener('click', e => {
      if (e.metaKey || e.ctrlKey || e.altKey || e.shiftKey) return;
      e.preventDefault();
      select(index);
      try { history.replaceState(null, '', tab.hash); } catch (_) { /* Local preview. */ }
    });
    tab.addEventListener('keydown', e => {
      if (e.altKey || e.metaKey || e.ctrlKey) return;
      let next;
      switch (e.key) {
        case 'ArrowLeft': next = mod(index - 1, tabs.length); break;
        case 'ArrowRight': next = mod(index + 1, tabs.length); break;
        case 'Home': next = 0; break;
        case 'End': next = tabs.length - 1; break;
        case ' ': next = index; break;
        default: return;
      }
      e.preventDefault();
      tabs[next].focus();
      tabs[next].click();
    });
  });
  const followHash = () => {
    const index = tabs.findIndex(tab => tab.hash === location.hash);
    if (index !== -1) select(index);
    const target = document.getElementById(location.hash.slice(1));
    if (target && target.tagName === 'DETAILS') target.open = true;
  };
  select(0);
  followHash();
  addEventListener('hashchange', followHash);
  all('a[href^="#"]').forEach(a => {
    const target = document.getElementById(a.hash.slice(1));
    if (target && target.tagName === 'DETAILS') a.addEventListener('click', () => { target.open = true; });
  });

  const heroLink = one('#hero-zoom');
  const heroImage = one('#hero-img');
  const keys = all('.scene-keys button');
  const scenes = keys.map(key => {
    const el = document.createElement('a');
    const img = document.createElement('img');
    el.href = 'assets/book-' + key.dataset.scene + '.webp';
    img.alt = key.dataset.alt;
    el.dataset.label = key.dataset.label;
    el.appendChild(img);
    return el;
  });
  let heroChoice = 0;
  keys.forEach((key,index) => key.addEventListener('click', () => {
    keys.forEach((btn,pos) => btn.setAttribute('aria-pressed', String(index === pos)));
    heroChoice = index;
    heroLink.href = heroImage.src = scenes[index].href;
    heroLink.setAttribute('aria-label', key.getAttribute('aria-label') + ' 확대');
    heroImage.alt = key.dataset.alt;
    one('#scene-title').textContent = key.dataset.label;
  }));
  one('.scene-keys').hidden = false;

  const viewer = one('#viewer');
  const photo = one('#viewer-img');
  const description = one('#viewer-desc');
  const previous = one('#prev');
  const next = one('#next');
  const close = one('#viewer-close');
  const full = one('#full-image');
  let gallery = [];
  let position = 0;
  let originatingLink;
  description.setAttribute('aria-live', 'polite');
  function enlarge(i) {
    position = mod(i, gallery.length);
    const source = gallery[position];
    const thumb = one('img', source);
    const multiple = gallery.length > 1;
    previous.hidden = next.hidden = !multiple;
    full.href = photo.src = source.href;
    photo.alt = thumb.alt;
    description.textContent = multiple ? (source.dataset.label || thumb.alt.replace(' 실제 한글판 화면. ', ' · ')) + '  (' + (position + 1) + '/' + gallery.length + ')' : '한글 패치 설치 화면';
  }
  if (typeof viewer.showModal === 'function') {
    all('a.zoom').forEach(link => {
      link.setAttribute('aria-haspopup', 'dialog');
      link.addEventListener('click', e => {
        if (e.metaKey || e.ctrlKey || e.altKey || e.shiftKey) return;
        e.preventDefault();
        originatingLink = link;
        const group = link.closest('.shots');
        gallery = link === heroLink ? scenes : group ? all('.zoom', group) : [link];
        enlarge(link === heroLink ? heroChoice : gallery.indexOf(link));
        viewer.showModal();
        close.focus({preventScroll:true});
      });
    });
    close.addEventListener('click', () => viewer.close());
    viewer.addEventListener('close', () => {
      if (originatingLink) originatingLink.focus({preventScroll:true});
      photo.removeAttribute('src');
    });
    viewer.addEventListener('click', e => { if (e.target === viewer) viewer.close(); });
    viewer.addEventListener('keydown', e => {
      if (e.metaKey || e.ctrlKey || e.altKey || gallery.length < 2) return;
      if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') {
        e.preventDefault();
        enlarge(position + (e.key === 'ArrowLeft' ? -1 : 1));
      }
    });
    previous.addEventListener('click', () => enlarge(position - 1));
    next.addEventListener('click', () => enlarge(position + 1));
  }

  all('.shots').forEach(group => {
    const figures = all('figure', group);
    if (figures.length < 2) return;
    const controls = document.createElement('div');
    controls.className = 'photo-nav';
    const status = document.createElement('span');
    status.className = 'sr-only';
    status.setAttribute('aria-live', 'polite');
    status.setAttribute('aria-atomic', 'true');
    let current = 0;
    const show = i => {
      current = mod(i, figures.length);
      figures.forEach((f, index) => {
        f.hidden = index !== current;
        f.setAttribute('role', 'figure');
      });
      status.textContent = (current + 1) + ' / ' + figures.length + ' ' + one('figcaption', figures[current]).textContent;
    };
    for (const [direction, label] of [[-1, '이전 화면'], [1, '다음 화면']]) {
      const button = document.createElement('button');
      button.type = 'button';
      button.setAttribute('aria-label', group.dataset.book + '편 ' + label);
      button.appendChild(one('svg', next).cloneNode(true));
      button.addEventListener('click', () => show(current + direction));
      controls.appendChild(button);
    }
    show(0);
    group.classList.add('enhanced');
    group.append(controls, status);
  });

  const toast = one('#notice');
  let timer;
  function notify(message) {
    clearTimeout(timer);
    toast.hidden = false;
    toast.textContent = message;
    timer = setTimeout(() => { toast.hidden = true; }, 3000);
  }
  all('button[data-copy]').forEach(button => {
    const value = document.getElementById(button.dataset.copy);
    if (!value) return;
    button.hidden = false;
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(value.textContent);
        notify((value.id === 'hash' ? 'ZIP 검증값을' : '저장 경로를') + ' 복사했습니다.');
      } catch (_) {
        const range = document.createRange();
        range.selectNodeContents(value);
        const selection = window.getSelection();
        selection.removeAllRanges();
        selection.addRange(range);
        notify('선택한 내용을 직접 복사해 주세요.');
      }
    });
  });
})();
