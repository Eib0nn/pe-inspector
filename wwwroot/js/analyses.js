let selectedId = null;   // id da analise

// read
async function loadAnalyses() {
    try {
        const analyses = await api("GET", "/api/analyses");
        const body = $("#analyses-body");
        body.innerHTML = "";                                   
        $("#empty-list").hidden = analyses.length > 0;
        $("#analyses-table").hidden = analyses.length === 0;

        for (const analysis of analyses) {
            const row = body.insertRow();
            addCell(row, analysis.nickname);
            addCell(row, analysis.fileName);
            addCell(row, analysis.architecture);
            addCell(row, analysis.type);
            addCell(row, formatSize(analysis.size));

            const actions = document.createElement("div");
            actions.className = "actions";
            actions.append(
                makeButton("Ver", "", () => showDetails(analysis.id)),
                makeButton("Excluir", "danger", () => deleteAnalysis(analysis))
            );
            row.insertCell().appendChild(actions);
        }
    } catch (error) {
        handleError(error);
    }
}

// read details
async function showDetails(id) {
    try {
        const analysis = await api("GET", `/api/analyses/${id}`);
        selectedId = analysis.id;
        $("#details-title").textContent = analysis.nickname;

        const fields = $("#details-fields");
        fields.innerHTML = "";
        addField(fields, "Arquivo", analysis.fileName);
        addField(fields, "SHA-256", analysis.sha256);
        addField(fields, "Tamanho", formatSize(analysis.size));
        addField(fields, "Arquitetura", analysis.architecture);
        addField(fields, "Formato", analysis.format);
        addField(fields, "Tipo", analysis.type);
        addField(fields, "Subsistema", analysis.subsystem);
        addField(fields, "Compilado em", analysis.compiledAt);
        addField(fields, "Entry point", analysis.entryPoint);
        addField(fields, "Image base", analysis.imageBase);
        addField(fields, "Analisado em", analysis.createdAt);
        addField(fields, "Notas", analysis.notes || "—");

        const sections = $("#sections-body");
        sections.innerHTML = "";
        for (const section of analysis.sections) {
            const row = sections.insertRow();
            addCell(row, section.name);
            addCell(row, formatSize(section.virtualSize));
            addCell(row, formatSize(section.rawSize));
            addCell(row, section.permissions);
        }

        const form = $("#edit-form");
        form.nickname.value = analysis.nickname;
        form.notes.value = analysis.notes;

        $("#details").hidden = false;
        $("#details").scrollIntoView({ behavior: "smooth" });
    } catch (error) {
        handleError(error);
    }
}

// upload do arquivo
$("#upload-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    clearMessage();
    const form = event.target;
    try {
        // FormData pega os campos do formulário ("file" e "nickname") e monta o multipart
        const created = await api("POST", "/api/analyses", new FormData(form));
        form.reset();
        showMessage(`Análise de "${created.fileName}" criada!`, "success");
        await loadAnalyses();
        showDetails(created.id);
    } catch (error) {
        handleError(error);
    }
});

// editar nicks e notas
$("#edit-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    clearMessage();
    const form = event.target;
    try {
        await api("PATCH", `/api/analyses/${selectedId}`, {
            nickname: form.nickname.value,
            notes: form.notes.value,
        });
        showMessage("Análise atualizada!", "success");
        await loadAnalyses();
        showDetails(selectedId);
    } catch (error) {
        handleError(error);
    }
});

async function deleteAnalysis(analysis) {
    if (!confirm(`Excluir a análise "${analysis.nickname}"?`)) return;
    clearMessage();
    try {
        await api("DELETE", `/api/analyses/${analysis.id}`);
        showMessage(`Análise "${analysis.nickname}" excluída.`, "success");
        if (selectedId === analysis.id) $("#details").hidden = true;
        loadAnalyses();
    } catch (error) {
        handleError(error);
    }
}

$("#close-details").addEventListener("click", () => {
    $("#details").hidden = true;
});

function addCell(row, text) {
    const cell = row.insertCell();
    cell.textContent = text;             
}

function addField(list, label, value) {
    const term = document.createElement("dt");
    term.textContent = label;
    const description = document.createElement("dd");
    description.textContent = value;
    list.append(term, description);
}

function makeButton(text, className, onClick) {
    const button = document.createElement("button");
    button.type = "button";
    button.textContent = text;
    if (className) button.className = className;
    button.addEventListener("click", onClick);
    return button;
}

function formatSize(bytes) {
    if (bytes < 1024) return `${bytes} B`;
    return `${(bytes / 1024).toLocaleString("pt-BR", { maximumFractionDigits: 1 })} KB`;
}