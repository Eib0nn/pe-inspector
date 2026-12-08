// troca de telas, login, cadastro e logout

function showMessage(text, type = "error") {
    const element = $("#message");
    element.textContent = text;          
    element.className = type;
    element.hidden = false;
}

function clearMessage() {
    $("#message").hidden = true;
}

function handleError(error) {
    if (error.status === 401) showAuthScreen();
    showMessage(error.message, "error");
}

function showAuthScreen() {
    $("#auth-screen").hidden = false;
    $("#main-screen").hidden = true;
    $("#user-area").hidden = true;
    $("#details").hidden = true;
}

function showMainScreen(user) {
    $("#auth-screen").hidden = true;
    $("#main-screen").hidden = false;
    $("#user-area").hidden = false;
    $("#user-name").textContent = `Olá, ${user.name}`;
    loadAnalyses();
}

// login
$("#login-form").addEventListener("submit", async (event) => {
    event.preventDefault();              
    clearMessage();
    const form = event.target;
    try {
        const user = await api("POST", "/api/login", {
            email: form.email.value,
            password: form.password.value,
        });
        form.reset();
        showMainScreen(user);
    } catch (error) {
        handleError(error);
    }
});

// register + login
$("#register-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    clearMessage();
    const form = event.target;
    const email = form.email.value;
    const password = form.password.value;
    try {
        await api("POST", "/api/register", { name: form.name.value, email: email, password: password });
        const user = await api("POST", "/api/login", { email: email, password: password });
        form.reset();
        showMessage("Conta criada!", "success");
        showMainScreen(user);
    } catch (error) {
        handleError(error);
    }
});

$("#logout-button").addEventListener("click", async () => {
    try {
        await api("POST", "/api/logout");
        showAuthScreen();
        showMessage("Você saiu.", "success");
    } catch (error) {
        handleError(error);
    }
});

document.addEventListener("DOMContentLoaded", async () => {
    try {
        const user = await api("GET", "/api/me");
        showMainScreen(user);
    } catch {
        showAuthScreen();
    }
});