import {
    getDocument,
    getDocumentContent,
    updateDocument,
    deleteDocument,
    getFolders,
    getTags,
    createTag,
    assignTagToDocument,
    removeTagFromDocument,
    ApiError
} from "./api.js";
import { validateRequired } from "./validate.js";
import { escapeHtml, statusBadge, formatType, formatSize, formatDate, showMessage, clearMessage } from "./format.js";

const documentId = new URLSearchParams(window.location.search).get("id");

const el = {
    loading: document.getElementById("loading"),
    notFound: document.getElementById("notFound"),
    loadError: document.getElementById("loadError"),
    loadErrorText: document.getElementById("loadErrorText"),
    detail: document.getElementById("documentDetail"),
    title: document.getElementById("docTitle"),
    status: document.getElementById("docStatus"),
    fileName: document.getElementById("docFileName"),
    type: document.getElementById("docType"),
    size: document.getElementById("docSize"),
    folder: document.getElementById("docFolder"),
    uploadedAt: document.getElementById("docUploadedAt"),
    updatedAt: document.getElementById("docUpdatedAt"),
    summary: document.getElementById("docSummary"),
    content: document.getElementById("docContent"),
    tagList: document.getElementById("tagList"),
    tagForm: document.getElementById("tagForm"),
    tagName: document.getElementById("tagName"),
    tagOptions: document.getElementById("tagOptions"),
    tagButton: document.getElementById("tagButton"),
    tagMessage: document.getElementById("tagMessage"),
    editForm: document.getElementById("editForm"),
    editTitle: document.getElementById("editTitle"),
    editFolder: document.getElementById("editFolder"),
    saveButton: document.getElementById("saveButton"),
    editMessage: document.getElementById("editMessage"),
    deleteStart: document.getElementById("deleteStart"),
    deleteConfirm: document.getElementById("deleteConfirm"),
    deleteButton: document.getElementById("deleteButton"),
    confirmDeleteButton: document.getElementById("confirmDeleteButton"),
    cancelDeleteButton: document.getElementById("cancelDeleteButton"),
    deleteMessage: document.getElementById("deleteMessage")
};

let folders = [];
let tags = [];

function show(section) {
    for (const s of [el.loading, el.notFound, el.loadError, el.detail]) {
        s.hidden = s !== section;
    }
}

async function load() {
    show(el.loading);

    if (!documentId) {
        show(el.notFound);
        return;
    }

    try {
        const [doc, folderList, tagList] = await Promise.all([getDocument(documentId), getFolders(), getTags()]);
        folders = folderList;
        tags = tagList;
        renderDocument(doc);
        renderFolderOptions(doc.folderId);
        show(el.detail);
        loadContent();
    } catch (err) {
        if (err instanceof ApiError && (err.status === 404 || err.status === 400)) {
            show(el.notFound);
            return;
        }
        el.loadErrorText.textContent = err instanceof ApiError ? err.message : "Unerwarteter Fehler.";
        show(el.loadError);
    }
}

// Der OCR-Text kommt separat (aus Elasticsearch) und darf die Detailseite nicht blockieren.
async function loadContent() {
    setContent("Text wird geladen …", true);
    try {
        const { content } = await getDocumentContent(documentId);
        if (content && content.trim()) {
            setContent(content, false);
        } else {
            setContent("Noch kein Text erkannt. Er erscheint hier, sobald die Texterkennung abgeschlossen ist.", true);
        }
    } catch (err) {
        setContent(err instanceof ApiError ? err.message : "Der erkannte Text konnte nicht geladen werden.", true);
    }
}

function setContent(text, pending) {
    el.content.classList.toggle("is-pending", pending);
    el.content.textContent = text;
}

function renderDocument(doc) {
    document.title = `${doc.title} – DocVault`;
    el.title.textContent = doc.title;
    el.status.innerHTML = statusBadge(doc.status);
    el.fileName.textContent = doc.fileName;
    el.type.textContent = formatType(doc.contentType);
    el.size.textContent = formatSize(doc.fileSize);
    el.folder.textContent = folders.find(f => f.id === doc.folderId)?.name ?? "Kein Ordner";
    el.uploadedAt.textContent = formatDate(doc.uploadedAt);
    el.updatedAt.textContent = doc.updatedAt ? formatDate(doc.updatedAt) : "Noch nicht geändert";

    el.summary.classList.toggle("is-pending", !doc.summary);
    el.summary.textContent = doc.summary
        ?? "Noch keine Zusammenfassung. Sie wird automatisch erstellt, sobald der Text des Dokuments erkannt wurde.";

    el.editTitle.value = doc.title;
    renderTags(doc.tags);
}

function renderTags(documentTags) {
    el.tagList.innerHTML = documentTags.map(tag => `
        <li class="badge">
            ${escapeHtml(tag.name)}
            <button type="button" class="tag-remove" data-tag-id="${tag.id}">
                <span class="visually-hidden">Tag entfernen</span>×
            </button>
        </li>
    `).join("") || '<li class="muted">Keine Tags</li>';

    el.tagOptions.innerHTML = "";
    for (const tag of tags) {
        const option = document.createElement("option");
        option.value = tag.name;
        el.tagOptions.appendChild(option);
    }
}

function renderFolderOptions(currentFolderId) {
    el.editFolder.innerHTML = '<option value="">Kein Ordner</option>';
    for (const folder of folders) {
        const option = document.createElement("option");
        option.value = folder.id;
        option.textContent = folder.name;
        option.selected = folder.id === currentFolderId;
        el.editFolder.appendChild(option);
    }
}

// Vorhandenen Tag zuweisen oder, falls es ihn noch nicht gibt, vorher anlegen.
el.tagForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    el.tagName.removeAttribute("aria-invalid");

    const name = el.tagName.value.trim();
    const nameError = validateRequired(name, "Tag", 50);
    if (nameError) {
        el.tagName.setAttribute("aria-invalid", "true");
        showMessage(el.tagMessage, nameError, "error");
        el.tagName.focus();
        return;
    }

    el.tagButton.disabled = true;
    try {
        let tag = tags.find(t => t.name === name);
        if (!tag) {
            tag = await createTag({ name });
            tags.push(tag);
        }
        await assignTagToDocument(documentId, tag.id);
        renderTags((await getDocument(documentId)).tags);
        el.tagForm.reset();
        clearMessage(el.tagMessage);
    } catch (err) {
        showMessage(el.tagMessage, err instanceof ApiError ? err.message : "Unerwarteter Fehler.", "error");
    } finally {
        el.tagButton.disabled = false;
    }
});

el.tagList.addEventListener("click", async (e) => {
    const button = e.target.closest(".tag-remove");
    if (!button) return;
    button.disabled = true;
    try {
        await removeTagFromDocument(documentId, button.dataset.tagId);
        renderTags((await getDocument(documentId)).tags);
    } catch (err) {
        button.disabled = false;
        showMessage(el.tagMessage, err instanceof ApiError ? err.message : "Unerwarteter Fehler.", "error");
    }
});

el.editForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    el.editTitle.removeAttribute("aria-invalid");

    const title = el.editTitle.value;
    const titleError = validateRequired(title, "Titel", 200);
    if (titleError) {
        el.editTitle.setAttribute("aria-invalid", "true");
        showMessage(el.editMessage, titleError, "error");
        el.editTitle.focus();
        return;
    }

    el.saveButton.disabled = true;
    try {
        const updated = await updateDocument(documentId, {
            title: title.trim(),
            folderId: el.editFolder.value || null
        });
        renderDocument(updated);
        showMessage(el.editMessage, "Änderungen gespeichert.", "success");
    } catch (err) {
        showMessage(el.editMessage, err instanceof ApiError ? err.message : "Unerwarteter Fehler.", "error");
    } finally {
        el.saveButton.disabled = false;
    }
});

// Loeschen in zwei Schritten statt Modal: erst "Loeschen ...", dann explizit bestaetigen.
el.deleteButton.addEventListener("click", () => {
    clearMessage(el.deleteMessage);
    el.deleteStart.hidden = true;
    el.deleteConfirm.hidden = false;
    el.cancelDeleteButton.focus();
});

el.cancelDeleteButton.addEventListener("click", () => {
    el.deleteConfirm.hidden = true;
    el.deleteStart.hidden = false;
    el.deleteButton.focus();
});

el.confirmDeleteButton.addEventListener("click", async () => {
    el.confirmDeleteButton.disabled = true;
    try {
        await deleteDocument(documentId);
        window.location.href = "/";
    } catch (err) {
        showMessage(el.deleteMessage, err instanceof ApiError ? err.message : "Unerwarteter Fehler.", "error");
        el.confirmDeleteButton.disabled = false;
    }
});

document.getElementById("retryButton").addEventListener("click", load);

await load();
