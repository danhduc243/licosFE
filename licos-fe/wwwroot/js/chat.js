
//Chat Dropdown
function toggleChatDropdown() {
    const dd = document.getElementById('chatDropdown');
    dd.classList.toggle('open');
}

document.addEventListener('click', (e) => {
    if (!e.target.closest('#chatIconBtn') && !e.target.closest('#chatDropdown')) {
        document.getElementById('chatDropdown')?.classList.remove('open');
    }
});

function renderMiniList(conversations) {
    const el = document.getElementById('miniConvList');
    if (!el) return;

    el.innerHTML = conversations.map(c => `
    <div class="mini-conv-item">
      <div class="mini-avatar" style="background:${c.color}">
        ${c.initials}
      </div>
      <div class="mini-conv-body">
        <div class="mini-conv-name">${c.name}</div>
        <div class="mini-conv-preview">${c.preview}</div>
      </div>
    </div>
  `).join('');
}