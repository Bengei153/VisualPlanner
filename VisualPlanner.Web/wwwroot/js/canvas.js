document.addEventListener('DOMContentLoaded', async () => {
    const root = document.getElementById('canvas-root');
    const flowShell = document.getElementById('flow-shell');
    const projectId = root.dataset.projectId;
    const projectName = root.dataset.projectName || 'Project';

    const data = await fetch(`/api/projects/${projectId}/flow-view`).then(r => r.json());
    const viewId = data.viewId;
    const placementByItem = Object.fromEntries(data.placements.map(p => [p.itemId, p]));

    const deleteOverlay = document.getElementById('delete-modal-overlay');
    const deleteModal = document.getElementById('delete-modal');

    // FR-023 step 1 — drives the confirmation dialog's affected-count display
    async function requestDelete(itemId) {
        const impact = await fetch(`/api/items/${itemId}/deletion-impact`).then(r => r.json());
        const item = data.items.find(i => i.id === itemId);

        deleteModal.innerHTML = `
        <h3 class="text-title-md font-title-md text-on-surface mb-sm">Delete "${escapeHtml(item?.title || item?.type || 'item')}"?</h3>
        <p class="text-body-sm font-body-sm text-on-surface-variant mb-lg">
            This affects <strong>${impact.childCount}</strong> child item(s) and <strong>${impact.affectedConnectionCount}</strong> connection(s).
            ${impact.childCount > 0 ? ' Choose what happens to its children:' : ' Connections touching this item will be removed.'}
        </p>
        <div class="flex flex-col gap-sm mb-lg">
            ${impact.childCount > 0 ? `
            <label class="flex items-center gap-sm text-body-sm">
                <input type="radio" name="delete-strategy" value="ReparentChildrenUp" checked /> Move children up a level, keep them
            </label>
            <label class="flex items-center gap-sm text-body-sm">
                <input type="radio" name="delete-strategy" value="CascadeDelete" /> Delete children too
            </label>` : ''}
        </div>
        <div class="flex justify-end gap-sm">
            <button id="delete-cancel" class="px-md py-1.5 text-body-sm text-on-surface-variant hover:text-on-surface">Cancel</button>
            <button id="delete-confirm" class="px-md py-1.5 rounded-full bg-error text-white text-body-sm font-medium hover:opacity-90">Delete</button>
        </div>`;

        deleteOverlay.classList.remove('hidden');
        deleteModal.querySelector('#delete-cancel').addEventListener('click', closeDeleteModal);
        deleteModal.querySelector('#delete-confirm').addEventListener('click', () => confirmDelete(itemId, impact.childCount > 0));
    }

    function closeDeleteModal() {
        deleteOverlay.classList.add('hidden');
        deleteModal.innerHTML = '';
    }

    // FR-023 step 2 — executes whichever choice the dialog returned
    async function confirmDelete(itemId, hasChildren) {
        const strategy = hasChildren
            ? deleteModal.querySelector('input[name="delete-strategy"]:checked').value
            : 'ReparentChildrenUp'; // no children present, so this value is inert either way

        const res = await fetch(`/api/items/${itemId}?strategy=${strategy}`, { method: 'DELETE' });
        if (!res.ok) { console.error(await res.json()); closeDeleteModal(); return; }

        applyLocalDeletion(itemId, strategy);
        closeDeleteModal();
    }

    // Mirrors DeleteItemCommand's actual server-side behavior locally, so the
    // canvas updates instantly instead of needing a full page reload.
    function applyLocalDeletion(itemId, strategy) {
        const item = data.items.find(i => i.id === itemId);
        if (!item) return;

        if (strategy === 'ReparentChildrenUp') {
            data.items.filter(i => i.parentId === itemId).forEach(child => {
                child.parentId = item.parentId ?? null;
                cy.getElementById(child.id).move({ parent: item.parentId ?? null });
            });
        } else {
            const toRemove = new Set();
            const collectDescendants = id => data.items.filter(i => i.parentId === id).forEach(c => { toRemove.add(c.id); collectDescendants(c.id); });
            collectDescendants(itemId);
            toRemove.forEach(id => cy.getElementById(id).remove());
            data.items = data.items.filter(i => !toRemove.has(i.id));
            data.connections = data.connections.filter(c => !toRemove.has(c.sourceItemId) && !toRemove.has(c.targetItemId));
        }

        // The item itself, and anything connected directly to it, goes either way (FR-023)
        data.items = data.items.filter(i => i.id !== itemId);
        data.connections = data.connections.filter(c => c.sourceItemId !== itemId && c.targetItemId !== itemId);
        cy.getElementById(itemId).remove();

        peekPanel.classList.add('hidden');
        if (!treeRoot.classList.contains('hidden')) renderTree();
    }

    const elements = [
        ...data.items.map((item, index) => {
            const placement = placementByItem[item.id];
            return {
                data: { id: item.id, label: item.title || item.type, type: item.type, parent: item.parentId ?? undefined },
                position: placement ? { x: placement.x, y: placement.y } : { x: (index % 5) * 180 + 60, y: Math.floor(index / 5) * 140 + 60 }
            };
        }),
        ...data.connections.map(c => ({ data: { id: c.id, source: c.sourceItemId, target: c.targetItemId, label: c.label ?? '' } }))
    ];

    // Palette straight from DESIGN.md — closest Cytoscape's canvas-based
    // rendering gets to the mockup's card look (solid fill/border, not glass/shadow).
    const cy = cytoscape({
        container: root,
        elements,
        style: [
            {
                selector: 'node', style: {
                    label: 'data(label)', 'text-valign': 'center', 'text-halign': 'center',
                    'background-color': '#ffffff', 'border-width': 1, 'border-color': '#e1e3e4',
                    color: '#191c1d', 'font-family': 'Geist, sans-serif', 'font-size': 13,
                    shape: 'round-rectangle', 'corner-radius': '8', width: 130, height: 52,
                    'text-wrap': 'ellipsis', 'text-max-width': '110px'
                }
            },
            { selector: '$node > node', style: { 'background-color': '#edeeef', 'border-color': '#c7c4d7' } }, // compound parents
            { selector: 'node:selected', style: { 'border-width': 2, 'border-color': '#4648d4' } },
            {
                selector: 'edge', style: {
                    'curve-style': 'bezier', 'target-arrow-shape': 'triangle',
                    'line-color': '#4648d4', 'target-arrow-color': '#4648d4',
                    'line-style': 'dashed', width: 2, label: 'data(label)',
                    'font-family': 'Geist, sans-serif', 'font-size': 11, color: '#464554'
                }
            },
            { selector: '.cdnd-drop-target', style: { 'border-width': 3, 'border-color': '#10B981' } }
        ],
        layout: { name: 'preset' }
    });

    cy.compoundDragAndDrop();
    const eh = cy.edgehandles();

    cy.on('cdnddrop', async (event, dropTarget) => {
        console.log('DROP TARGET:', dropTarget.id(), 'has parent:', dropTarget.data('parent'), 'exists in data.items:', data.items.some(i => i.id === dropTarget.id()));
        if (connectModeOn) return;

        // compound-drag-and-drop only reliably supports one level of nesting.
        // Dropping onto an already-nested target is exactly the case that
        // produced the phantom/unresolvable id — block it here instead of
        // letting the extension attempt something outside what it supports.
        if (dropTarget.data('parent')) {
            alert('That item is already nested — for a third level, use the File Structure view instead.');
            const node = event.target;
            const previousParentId = data.items.find(i => i.id === node.id())?.parentId ?? null;
            node.move({ parent: previousParentId ?? null }); // undo whatever the extension already applied visually
            return;
        }

        const node = event.target;
        const previousParentId = data.items.find(i => i.id === node.id())?.parentId ?? null;
        const pos = node.position();
        const res = await postJson(`/api/items/${node.id()}/move`, { viewId, x: pos.x, y: pos.y, droppedOnItemId: dropTarget.id() });
        if (!res.ok) {
            const body = await res.json().catch(() => ({}));
            alert(body.error || 'Could not nest that item there.');
            node.move({ parent: previousParentId ?? null });
            return;
        }
        const item = data.items.find(i => i.id === node.id());
        if (item) item.parentId = dropTarget.id();
    });

    cy.on('dragfree', 'node', async (event) => {
        const node = event.target;
        if (node.hasClass('cdnd-grabbed-node')) return;
        const pos = node.position();
        await postJson(`/api/items/${node.id()}/move`, { viewId, x: pos.x, y: pos.y, droppedOnItemId: null });
    });

    cy.on('ehcomplete', async (event, sourceNode, targetNode, addedEles) => {
        addedEles.remove();
        const label = window.prompt('Connection label (optional):', '') || null;
        const res = await fetch('/api/connections', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ projectId, sourceItemId: sourceNode.id(), targetItemId: targetNode.id(), direction: 'None', label })
        });
        if (!res.ok) { console.error(await res.json()); return; }
        const connectionId = await res.json();
        cy.add({ data: { id: connectionId, source: sourceNode.id(), target: targetNode.id(), label: label ?? '' } });
        data.connections.push({ id: connectionId, sourceItemId: sourceNode.id(), targetItemId: targetNode.id(), direction: 'None', label });
    });

    // FR-013 / FR-024 — glass hover-peek, matching the mockup's component exactly (real DOM, no Cytoscape limitation here)
    const peekPanel = document.getElementById('peek-panel');
    cy.on('tap', 'node', (event) => {
        const item = data.items.find(i => i.id === event.target.id());
        const renderedPos = event.target.renderedPosition();
        const rootRect = root.getBoundingClientRect();
        peekPanel.innerHTML = `
            <h5 class="text-title-md font-title-md text-on-surface mb-1">${escapeHtml(item.title || '(untitled)')}</h5>
            <p class="text-body-sm font-body-sm text-on-surface-variant">${escapeHtml(item.type)}</p>`;
        peekPanel.style.left = `${rootRect.left + renderedPos.x + 20}px`;
        peekPanel.style.top = `${rootRect.top + renderedPos.y}px`;
        peekPanel.classList.remove('hidden');
    });
    cy.on('grab', 'node', () => peekPanel.classList.add('hidden'));

    document.getElementById('tidy-button')?.addEventListener('click', async () => {
        const snapshot = await fetch(`/api/views/${viewId}/placements/auto-organize`, { method: 'POST' }).then(r => r.json());
        snapshot.forEach(s => cy.getElementById(s.itemId).position({ x: s.x, y: s.y }));
        window.__lastAutoOrganizeSnapshot = snapshot;
    });
    document.getElementById('undo-tidy-button')?.addEventListener('click', async () => {
        const snapshot = window.__lastAutoOrganizeSnapshot;
        if (!snapshot) return;
        await postJson(`/api/views/${viewId}/placements/auto-organize/undo`, snapshot);
        snapshot.forEach(s => cy.getElementById(s.itemId).position({ x: s.x, y: s.y }));
    });

    document.getElementById('focus-toggle')?.addEventListener('click', (event) => {
        const isFocused = document.body.classList.toggle('focus-mode');
        const icon = event.currentTarget.querySelector('.material-symbols-outlined');
        if (icon) icon.textContent = isFocused ? 'visibility' : 'visibility_off';
        window.setTimeout(() => {
            cy.resize();
            if (!treeRoot || treeRoot.classList.contains('hidden')) cy.fit(undefined, 72);
        }, 180);
    });

    let newItemOffset = 0;
    document.getElementById('add-item-button')?.addEventListener('click', async () => {
        const typeInput = document.getElementById('new-item-type');
        const titleInput = document.getElementById('new-item-title');
        const type = typeInput.value.trim();
        const title = titleInput.value.trim();
        if (!type) { typeInput.focus(); return; }

        const res = await fetch('/api/items', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ projectId, type, title, body: '', parentId: null })
        });
        if (!res.ok) { console.error(await res.json()); return; }
        const itemId = await res.json();

        const x = 100 + (newItemOffset % 5) * 180;
        const y = 100 + Math.floor(newItemOffset / 5) * 140;
        newItemOffset++;

        cy.add({ data: { id: itemId, label: title || type, type }, position: { x, y } });
        data.items.push({ id: itemId, type, title, parentId: null });
        await postJson(`/api/items/${itemId}/move`, { viewId, x, y, droppedOnItemId: null });
        typeInput.value = ''; titleInput.value = '';
    });

    // --- Tabs (FR-021) ---
    const treeRoot = document.getElementById('tree-root');
    const flowToolbar = document.getElementById('flow-toolbar');

    document.getElementById('tab-flow').addEventListener('click', () => switchTab('flow'));
    document.getElementById('tab-file-structure').addEventListener('click', () => switchTab('file-structure'));

    function switchTab(tab) {
        const isFlow = tab === 'flow';
        flowShell.classList.toggle('hidden', !isFlow);
        flowToolbar.classList.toggle('hidden', !isFlow);
        treeRoot.classList.toggle('hidden', isFlow);
        const activeCls = 'flex items-center gap-xs px-lg py-1.5 font-medium rounded-full transition-all bg-primary text-on-primary';
        const inactiveCls = 'flex items-center gap-xs px-lg py-1.5 font-medium rounded-full transition-all text-on-surface-variant hover:text-on-surface';
        document.getElementById('tab-flow').className = isFlow ? activeCls : inactiveCls;
        document.getElementById('tab-file-structure').className = isFlow ? inactiveCls : activeCls;
        peekPanel.classList.add('hidden');
        if (isFlow) { cy.resize(); cy.fit(undefined, 72); } else { renderTree(); }
    }

    // --- File-Structure tree, styled to match the mockup's tree rows exactly (FR-012) ---
    function connectionCountFor(itemId) {
        return data.connections.filter(c => c.sourceItemId === itemId || c.targetItemId === itemId).length;
    }

    function renderTree() {
        treeRoot.innerHTML = '';
        const shell = document.createElement('div');
        shell.className = 'max-w-4xl w-full mx-auto space-y-xl';
        shell.innerHTML = `
            <div class="flex items-end justify-between border-b border-surface-variant/30 pb-lg gap-lg">
                <div>
                    <h1 class="text-headline-lg font-headline-lg text-on-surface mb-xs">File Structure</h1>
                    <p class="text-body-base font-body-base text-on-surface-variant">Hierarchical view of ${escapeHtml(projectName)}.</p>
                </div>
                <div class="flex items-center gap-md">
                    <button data-action="new-folder" class="flex items-center gap-xs text-sm font-medium text-primary hover:text-primary-container transition-colors" type="button">
                        <span class="material-symbols-outlined text-[18px]">add</span>
                        New Folder
                    </button>
                    <button data-action="upload-asset" class="flex items-center gap-xs text-sm font-medium text-secondary hover:text-secondary-container transition-colors" type="button">
                        <span class="material-symbols-outlined text-[18px]">upload</span>
                        Upload Asset
                    </button>
                </div>
            </div>
            <div data-tree-list class="bg-surface-container-lowest rounded-xl border border-surface-variant/50 shadow-sm overflow-hidden flex flex-col"></div>
            <div data-root-drop class="w-full border-2 border-dashed border-outline-variant rounded-xl p-xl flex flex-col items-center justify-center text-center bg-surface/50 hover:bg-surface-container-low transition-colors cursor-pointer">
                <div class="w-16 h-16 rounded-xl bg-primary/10 flex items-center justify-center mb-md">
                    <span class="material-symbols-outlined text-primary text-3xl">note_add</span>
                </div>
                <h3 class="text-title-md font-title-md text-on-surface mb-xs">Drop files to upload</h3>
                <p class="text-body-sm font-body-sm text-on-surface-variant max-w-sm">
                    Drag and drop your documents, images, or reference files here to add them to the workspace root.
                </p>
            </div>`;

        const treeList = shell.querySelector('[data-tree-list]');
        const treeLevel = buildTreeLevel(null, 0);
        if (treeLevel.childElementCount === 0) {
            treeList.innerHTML = '<div class="p-lg text-body-sm font-body-sm text-on-surface-variant italic">No items in this workspace yet.</div>';
        } else {
            treeList.appendChild(treeLevel);
        }

        treeList.addEventListener('dragover', e => e.preventDefault());
        treeList.addEventListener('drop', e => handleTreeDrop(e, null));
        shell.querySelector('[data-root-drop]').addEventListener('dragover', e => e.preventDefault());
        shell.querySelector('[data-root-drop]').addEventListener('drop', e => handleTreeDrop(e, null));
        shell.querySelector('[data-action="new-folder"]').addEventListener('click', () => prepareQuickAdd('Folder', 'New Folder'));
        shell.querySelector('[data-action="upload-asset"]').addEventListener('click', () => prepareQuickAdd('Asset', 'Uploaded Asset'));
        treeRoot.appendChild(shell);
    }

    function buildTreeLevel(parentId, depth) {
        const wrapper = document.createElement('div');
        data.items.filter(i => (i.parentId ?? null) === parentId).forEach(item => {
            const hasChildren = data.items.some(i => i.parentId === item.id);
            const isFolder = hasChildren || (item.type || '').toLowerCase().includes('folder');
            const connCount = connectionCountFor(item.id);
            const row = document.createElement('div');
            row.className = depth === 0 ? 'group border-b border-surface-variant/30 last:border-0' : 'group/item';
            row.innerHTML = `
                <div class="drag-row flex items-center gap-md ${depth === 0 ? 'p-md' : 'p-sm rounded-lg'} hover:bg-surface-container-low transition-colors cursor-pointer" draggable="true">
                    ${depth === 0 ? '<span class="material-symbols-outlined text-on-surface-variant text-[20px]">chevron_right</span>' : ''}
                    <span class="material-symbols-outlined ${isFolder ? 'text-primary' : 'text-on-surface-variant/60'} text-[18px]">${isFolder ? 'folder' : 'description'}</span>
                    <span class="${depth === 0 ? 'text-title-md font-title-md' : 'text-body-base font-body-base'} text-on-surface flex-1 min-w-0 truncate">${escapeHtml(item.title || item.type)}</span>
                    ${connCount > 0 ? `<div class="flex items-center gap-xs bg-secondary/10 text-secondary px-sm py-0.5 rounded-full border border-secondary/20">
                        <span class="material-symbols-outlined text-[14px]">link</span><span class="text-code-label font-code-label">${connCount}</span></div>` : ''}
                    <div class="opacity-0 group-hover:opacity-100 group-hover/item:opacity-100 flex items-center gap-sm transition-opacity">
                        <button class="delete-btn text-on-surface-variant hover:text-error" data-item-id="${item.id}">
                            <span class="material-symbols-outlined text-[18px]">delete</span></button>
                    </div>
                </div>`;

            const dragRow = row.querySelector('.drag-row');
            dragRow.addEventListener('dragstart', e => e.dataTransfer.setData('text/item-id', item.id));
            dragRow.addEventListener('dragover', e => { e.preventDefault(); e.stopPropagation(); });
            dragRow.addEventListener('drop', e => { e.stopPropagation(); handleTreeDrop(e, item.id); });
            row.querySelector('.delete-btn').addEventListener('click', e => {
                e.stopPropagation();
                requestDelete(item.id);
            });

            if (hasChildren) {
                const childBox = document.createElement('div');
                childBox.className = 'pl-xl pr-md py-sm flex flex-col border-l-2 border-surface-variant/20 ml-[34px] space-y-sm';
                childBox.appendChild(buildTreeLevel(item.id, depth + 1));
                row.appendChild(childBox);
            }
            wrapper.appendChild(row);
        });
        return wrapper;
    }

    function prepareQuickAdd(type, title) {
        switchTab('flow');
        const typeInput = document.getElementById('new-item-type');
        const titleInput = document.getElementById('new-item-title');
        typeInput.value = type;
        titleInput.value = title;
        titleInput.focus();
        titleInput.select();
    }

    async function handleTreeDrop(event, newParentId) {
    event.preventDefault();
    const itemId = event.dataTransfer.getData('text/item-id');
    if (!itemId || itemId === newParentId) return;
        const res = await fetch(`/api/items/${itemId}/reparent`, {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ newParentId: newParentId ?? null })
        });
        if (!res.ok) {
            const body = await res.json().catch(() => ({}));
            alert(body.error || 'Could not move that item.');
            return; // server didn't change anything — don't touch local state either
        }
        data.items.find(i => i.id === itemId).parentId = newParentId ?? null;
        renderTree();
        cy.getElementById(itemId).move({ parent: newParentId ?? null });
    }

    function escapeHtml(value) {
        return String(value ?? '').replace(/[&<>"']/g, char => ({
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#39;'
        })[char]);
    }

    let connectModeOn = false;
    document.getElementById('connect-mode-toggle')?.addEventListener('click', (e) => {
        connectModeOn = !connectModeOn;
        if (connectModeOn) eh.enableDrawMode(); else eh.disableDrawMode();
        e.currentTarget.className = connectModeOn
            ? 'flex items-center gap-xs text-sm font-medium text-primary pb-1.5'
            : 'flex items-center gap-xs text-sm font-medium text-on-surface-variant hover:text-on-surface pb-1.5';
    });

    let peekPollTimer = null;

async function showPeek(node) {
    clearInterval(peekPollTimer);
    const item = data.items.find(i => i.id === node.id());
    const renderedPos = node.renderedPosition();
    const rootRect = root.getBoundingClientRect();
    peekPanel.style.left = `${rootRect.left + renderedPos.x + 20}px`;
    peekPanel.style.top = `${rootRect.top + renderedPos.y}px`;
    peekPanel.classList.remove('hidden');

    await renderPeekContent(item);
    // FR-018/019 — poll while anything's still processing, matching FR-020's "processing…" fallback
    peekPollTimer = setInterval(async () => {
        if (peekPanel.classList.contains('hidden')) { clearInterval(peekPollTimer); return; }
        await renderPeekContent(item);
    }, 4000);
}

async function renderPeekContent(item) {
    const attachments = await fetch(`/api/items/${item.id}/attachments`).then(r => r.json());
    const stillProcessing = attachments.some(a => (a.kind === 'Voice' && !a.transcript) || (a.kind === 'Pdf' && !a.extractedText));

    peekPanel.innerHTML = `
        <h5 class="text-title-md font-title-md text-on-surface mb-1">${escapeHtml(item.title || '(untitled)')}</h5>
        <p class="text-body-sm font-body-sm text-on-surface-variant mb-sm">${escapeHtml(item.type)}</p>
        <div class="space-y-sm mb-sm">${attachments.map(renderAttachmentRow).join('')}</div>
        <label class="text-body-sm text-primary font-medium cursor-pointer hover:opacity-80">
            + Attach file
            <input type="file" class="hidden peek-file-input" />
        </label>
        <button class="peek-delete-btn block mt-sm text-error text-body-sm font-medium hover:opacity-80" data-item-id="${item.id}">Delete</button>`;

    peekPanel.querySelector('.peek-delete-btn').addEventListener('click', () => requestDelete(item.id));
    peekPanel.querySelector('.peek-file-input').addEventListener('change', (e) => uploadAttachment(item.id, e.target.files[0]));

    if (!stillProcessing) clearInterval(peekPollTimer);
}

function renderAttachmentRow(a) {
    if (a.kind === 'Image') return `<img src="/api/items/${a.itemId ?? ''}/attachments/${a.id}/file" class="w-full rounded-lg border border-surface-variant/30" />`;
    if (a.kind === 'Voice') return `<p class="text-body-sm italic text-on-surface-variant">${escapeHtml(a.transcript || 'Transcribing…')}</p>`;
    if (a.kind === 'Pdf') return `<p class="text-body-sm italic text-on-surface-variant">${escapeHtml((a.extractedText || 'Extracting text…').slice(0, 120))}</p>`;
    return '';
}

async function uploadAttachment(itemId, file) {
    if (!file) return;
    const kind = file.type.startsWith('image/') ? 'Image' : file.type === 'application/pdf' ? 'Pdf' : 'Voice';
    const form = new FormData();
    form.append('file', file);
    form.append('kind', kind);
    const res = await fetch(`/api/items/${itemId}/attachments`, { method: 'POST', body: form });
    if (!res.ok) { alert('Upload failed — check the file is under 25MB.'); return; }
    const item = data.items.find(i => i.id === itemId);
    await renderPeekContent(item);
    if (kind !== 'Image') peekPollTimer = setInterval(() => renderPeekContent(item), 4000);
}

    async function postJson(url, body) {
        const res = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
        if (!res.ok) console.error(await res.json());
        return res;
    }
});
