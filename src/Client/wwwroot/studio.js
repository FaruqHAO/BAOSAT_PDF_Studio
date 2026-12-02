"use strict";

const byId = id => document.getElementById(id);
let previewUrl;

export function clearPreview() {
    if (previewUrl) URL.revokeObjectURL(previewUrl);
    previewUrl = undefined;
    const link = byId("result-preview");
    if (link) {
        link.hidden = true;
        link.removeAttribute("href");
    }
}

function jsonObject(id) {
    const source = byId(id).value.trim();
    if (!source) return {};
    const value = JSON.parse(source);
    if (!value || Array.isArray(value) || typeof value !== "object") {
        throw new Error("Advanced fields and headers must each be a JSON object.");
    }
    return value;
}

async function showResponse(response, status, output, fallback) {
    const type = response.headers.get("Content-Type") ?? "";
    const disposition = response.headers.get("Content-Disposition") ?? "";
    const trace = response.headers.get("Gotenberg-Trace");
    status.textContent = [`HTTP ${response.status}`, trace && `Trace ${trace}`].filter(Boolean).join(" · ");
    if (response.status === 204) {
        status.textContent += " · Accepted for webhook delivery";
        return;
    }
    if (!response.ok || (type.includes("json") && !disposition)) {
        const value = (await response.text()).slice(0, 16000);
        if (output) {
            output.hidden = false;
            output.textContent = value;
        } else if (value) {
            status.textContent += ` · ${value.slice(0, 200)}`;
        }
        return;
    }

    const data = await response.blob();
    const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1];
    let name = /filename="?([^";]+)"?/i.exec(disposition)?.[1] ?? fallback;
    if (encoded) {
        try { name = decodeURIComponent(encoded); } catch { /* use fallback */ }
    }
    const url = URL.createObjectURL(data);
    const link = document.createElement("a");
    link.href = url;
    link.download = name;
    link.click();
    if (type.split(";")[0] === "application/pdf") {
        clearPreview();
        previewUrl = url;
        const preview = byId("result-preview");
        if (preview) {
            preview.href = url;
            preview.hidden = false;
        }
    } else {
        setTimeout(() => URL.revokeObjectURL(url), 5000);
    }
    status.textContent += " · Download ready";
}

export function initialize() {
    const operation = byId("operation");
    const files = byId("files");
    const drop = byId("drop-zone");
    const toolButtons = document.querySelectorAll("[data-tool]");
    const updateFileList = () => {
        byId("file-selection").textContent = Array.from(files.files, file => file.name).join(", ") || "No files selected";
    };
    files.addEventListener("change", updateFileList);
    drop.addEventListener("dragover", event => {
        event.preventDefault();
        drop.classList.add("is-dragging");
    });
    drop.addEventListener("dragleave", () => drop.classList.remove("is-dragging"));
    drop.addEventListener("drop", event => {
        event.preventDefault();
        drop.classList.remove("is-dragging");
        if (event.dataTransfer.files.length) {
            files.files = event.dataTransfer.files;
            updateFileList();
        }
    });
    for (const button of toolButtons) {
        button.addEventListener("click", () => {
            operation.value = button.dataset.tool;
            updateOperation();
            operation.focus();
        });
    }
    const updateOperation = () => {
        const selected = operation.selectedOptions[0];
        byId("tool-title").textContent = selected.textContent;
        for (const button of toolButtons) {
            button.setAttribute("aria-pressed", String(button.dataset.tool === selected.value));
        }
        byId("endpoint").textContent = `POST /api/workspace/operations/${selected.value}`;
        byId("file-hint").textContent = /\/(html|markdown)$/.test(selected.dataset.route)
            ? "Upload index.html as the entry file. Add any assets or Markdown files to the same request."
            : "When uploading multiple files, check the operation’s documentation for how it orders or names them.";
        byId("fields").replaceChildren();
        for (const name of selected.dataset.fields.split(",").filter(Boolean)) {
            const label = document.createElement("label");
            const input = document.createElement(name === "stages" ? "textarea" : "input");
            label.textContent = name;
            input.dataset.field = name;
            if (name === "password") input.type = "password";
            if (name === "stages") input.placeholder = '[{"op":"optimize"}]';
            label.append(input);
            byId("fields").append(label);
        }
    };
    updateOperation();
    operation.addEventListener("change", updateOperation);

    byId("operation-form").addEventListener("submit", async event => {
        event.preventDefault();
        const status = byId("status");
        const output = byId("response");
        const button = byId("submit");
        output.hidden = true;
        button.disabled = true;
        status.textContent = "Processing…";
        try {
            const body = new FormData();
            for (const id of ["files", "archives"]) {
                for (const file of byId(id).files) body.append(id, file);
            }
            const fields = jsonObject("extra-fields");
            for (const input of byId("fields").querySelectorAll("[data-field]")) {
                if (input.value && !Object.hasOwn(fields, input.dataset.field)) {
                    body.append(input.dataset.field, input.value);
                }
            }
            for (const [name, value] of Object.entries(fields)) {
                body.append(name, typeof value === "string" ? value : JSON.stringify(value));
            }

            const headers = new Headers({ "X-Api-Key": byId("api-key").value.trim() });
            for (const [name, value] of Object.entries(jsonObject("extra-headers"))) {
                if (!/^(gotenberg-[a-z-]+|traceparent|baggage)$/i.test(name)) {
                    throw new Error("Advanced headers accept Gotenberg headers, traceparent, and baggage.");
                }
                headers.set(name, typeof value === "string" ? value : JSON.stringify(value));
            }
            const result = await fetch(`/api/workspace/operations/${encodeURIComponent(operation.value)}`, {
                method: "POST", headers, body
            });
            await showResponse(result, status, output, "result");
        } catch (error) {
            status.textContent = error.message;
        } finally {
            button.disabled = false;
        }
    });

    byId("demo").addEventListener("click", async event => {
        const button = event.currentTarget;
        const status = byId("demo-status");
        button.disabled = true;
        status.textContent = "Generating…";
        try {
            const response = await fetch("/api/demo", { method: "POST" });
            await showResponse(response, status, null, "baosat-sample-invoice.pdf");
        } catch (error) {
            status.textContent = error.message;
        } finally {
            button.disabled = false;
        }
    });

    fetch("/api/health").then(async response => {
        const value = await response.json();
        const engine = byId("engine-status");
        if (!engine) return;
        const online = response.ok && value.status === "up";
        engine.dataset.online = String(online);
        engine.textContent = online ? "● Engine online" : `Engine unavailable · HTTP ${response.status}`;
    }).catch(() => {
        const engine = byId("engine-status");
        if (engine) engine.textContent = "Engine status unavailable";
    });
}
