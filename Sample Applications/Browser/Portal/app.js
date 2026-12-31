const root = document.documentElement;
const themeToggle = document.getElementById('theme-toggle');
const filterButtons = Array.from(document.querySelectorAll('.filter-pill'));
const searchInput = document.getElementById('sample-search');
const gridItems = Array.from(document.querySelectorAll('#sample-grid .grid-item'));
const visibleCountEl = document.getElementById('visible-count');
const emptyStateEl = document.getElementById('empty-state');
const resetFiltersBtn = document.getElementById('reset-filters');

let activeCategory = 'all';
let searchQuery = '';

function getEffectiveTheme() {
  const attr = root.getAttribute('data-theme');
  if (attr === 'light' || attr === 'dark') return attr;
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

function updateThemeButton() {
  if (!themeToggle) return;
  const dark = getEffectiveTheme() === 'dark';
  themeToggle.setAttribute('aria-pressed', String(dark));
  themeToggle.setAttribute('aria-label', dark ? 'Switch to light theme' : 'Switch to dark theme');
}

themeToggle?.addEventListener('click', () => {
  const next = getEffectiveTheme() === 'dark' ? 'light' : 'dark';
  root.setAttribute('data-theme', next);
  try {
    localStorage.setItem('librewpf-theme', next);
  } catch {}
  updateThemeButton();
});

updateThemeButton();

function applyFiltersNow() {
  const q = searchQuery.trim().toLowerCase();
  let visible = 0;

  for (const item of gridItems) {
    const cat = item.dataset.category || '';
    const hay = item.dataset.search || '';
    const matchCat = activeCategory === 'all' || cat === activeCategory;
    const matchQuery = !q || hay.includes(q);
    const show = matchCat && matchQuery;
    item.hidden = !show;
    if (show) visible++;
  }

  if (visibleCountEl) visibleCountEl.textContent = String(visible);
  if (emptyStateEl) emptyStateEl.hidden = visible > 0;
}

function applyFilters(animate) {
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (animate && !reduced && typeof document.startViewTransition === 'function') {
    document.startViewTransition(() => applyFiltersNow());
  } else {
    applyFiltersNow();
  }
}

for (const btn of filterButtons) {
  btn.addEventListener('click', () => {
    const nextCat = btn.dataset.category || 'all';
    if (nextCat === activeCategory) return;
    activeCategory = nextCat;
    for (const other of filterButtons) {
      const isCurrent = other === btn;
      other.classList.toggle('is-active', isCurrent);
      other.setAttribute('aria-pressed', String(isCurrent));
    }
    applyFilters(true);
  });
}

searchInput?.addEventListener('input', (e) => {
  searchQuery = e.target.value || '';
  applyFilters(false);
});

resetFiltersBtn?.addEventListener('click', () => {
  activeCategory = 'all';
  searchQuery = '';
  if (searchInput) searchInput.value = '';
  for (const btn of filterButtons) {
    const isAll = btn.dataset.category === 'all';
    btn.classList.toggle('is-active', isAll);
    btn.setAttribute('aria-pressed', String(isAll));
  }
  applyFilters(true);
});
