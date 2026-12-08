const $ = (selector) => document.querySelector(selector);

async function api(method, url, body) {
    const options = { method: method, headers: {} };

    if (body instanceof FormData) {
        // browser monta o multipart/form-data sozinho
        options.body = body;
    } else if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    // cookie automatico
    const response = await fetch(url, options);

    let data = null;
    if (response.status !== 204) {               
        try {
            data = await response.json();
        } catch {
        }
    }

    if (!response.ok) {                          
        const message = data && data.error ? data.error : `Erro HTTP ${response.status}`;
        const error = new Error(message);
        error.status = response.status;            
        throw error;
    }
    return data;
}