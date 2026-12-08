CREATE TABLE IF NOT EXISTS usuarios (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    nome       TEXT NOT NULL,
    email      TEXT NOT NULL UNIQUE,
    senha_hash TEXT NOT NULL                 
);

CREATE TABLE IF NOT EXISTS analises (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    usuario_id      INTEGER NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
    apelido         TEXT NOT NULL,           
    notas           TEXT NOT NULL DEFAULT '',
    nome_arquivo    TEXT NOT NULL,           
    sha256          TEXT NOT NULL,           
    tamanho         INTEGER NOT NULL,        
    arquitetura     TEXT NOT NULL,           -- x86; x64; ARM64
    formato         TEXT NOT NULL,           -- PE32 ; PE32+
    tipo            TEXT NOT NULL,           -- EXE ; DLL
    subsistema      TEXT NOT NULL,           -- CLI ; GUI
    data_compilacao TEXT NOT NULL,
    entry_point     TEXT NOT NULL,           
    image_base      TEXT NOT NULL,           
    secoes          TEXT NOT NULL,           
    criado_em       TEXT NOT NULL DEFAULT (datetime('now')),
    UNIQUE (usuario_id, sha256)              -- se for o mesmo arquivo 2x == 409
);

-- cada login cria um token aleatório, que vai para o cookie do navegador
CREATE TABLE IF NOT EXISTS sessoes (
    token      TEXT PRIMARY KEY,
    usuario_id INTEGER NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
    criado_em  TEXT NOT NULL DEFAULT (datetime('now'))
);