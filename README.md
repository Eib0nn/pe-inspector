# PE Inspector

Aplicação web para analisar executáveis do Windows (`.exe` e `.dll`). O usuário cria uma conta, envia um arquivo e o servidor lê os cabeçalhos do formato **PE** (Portable Executable): arquitetura, formato (32/64 bits), tipo, subsistema, data de compilação, entry point, image base e a tabela de seções com as permissões de cada uma. Cada análise fica salva e pode ser consultada, editada e excluída.

## Tecnologias

| Camada | Tecnologia |
|---|---|
| Backend | C# com ASP.NET Core 8 (minimal API) |
| Banco de dados | SQLite (pacote `Microsoft.Data.Sqlite`) |
| Senhas | BCrypt (pacote `BCrypt.Net-Next`) |
| Frontend | HTML semântico, CSS responsivo e JavaScript puro (`fetch` + DOM) |
| HTTPS | Kestrel com o certificado de desenvolvimento do .NET |

## Como rodar

Requisitos: .NET 8 SDK (no Ubuntu/WSL: `sudo apt install dotnet-sdk-8.0`).

```bash
git clone https://github.com/Eib0nn/pe-inspector.git
cd pe-inspector
dotnet dev-certs https      # gera o certificado HTTPS local (só na primeira vez)
dotnet run
```

Acesse **https://localhost:5001**. Quem acessar `http://localhost:5000` é redirecionado para HTTPS.

O banco `peinspector.db` é criado automaticamente na primeira execução, a partir de `db/schema.sql` (tabelas) e `db/seed.sql` (dados de exemplo).

**Usuários de exemplo:**

| Email | Senha |
|---|---|
| `demo@peinspector.local` | `demo123` |
| `outro@peinspector.local` | `outro123` |

## Estrutura do projeto

```
Program.cs                 inicialização: erros, HTTPS, arquivos estáticos, banco e rotas
db/schema.sql              criação das tabelas (usuarios, analises, sessoes)
db/seed.sql                dados de exemplo
Data/Banco.cs              conexão com o SQLite
Http/ApiResponses.cs       formato padrão dos erros: {"error": "..."}
Security/Auth.cs           sessão por cookie: criar, consultar e apagar
Security/Passwords.cs      hash de senha com BCrypt
Models/                    classes que viram JSON (Analysis, Section, UserInfo...)
Services/PeParser.cs       leitura dos cabeçalhos PE (C# puro, sem nada de web)
Routes/AuthRoutes.cs       /api/register, /api/login, /api/logout, /api/me
Routes/AnalysisRoutes.cs   CRUD de /api/analyses
wwwroot/index.html         página única do frontend
wwwroot/css/style.css      estilos (responsivo)
wwwroot/js/api.js          função api(): o único ponto que chama fetch
wwwroot/js/app.js          telas, login, cadastro e logout
wwwroot/js/analyses.js     CRUD de análises na tela
```

## API REST

Todas as respostas são JSON. Erros seguem o formato `{"error": "mensagem"}`.

### Autenticação

| Método | Rota | Corpo | Respostas |
|---|---|---|---|
| POST | `/api/register` | `{name, email, password}` | 201, 400, 409 (email já cadastrado) |
| POST | `/api/login` | `{email, password}` | 200 + cookie de sessão, 400, 401 |
| POST | `/api/logout` | — | 204 |
| GET | `/api/me` | — | 200, 401 |

### Análises (todas exigem login)

| Método | Rota | Corpo | Respostas |
|---|---|---|---|
| GET | `/api/analyses` | — | 200, 401 |
| GET | `/api/analyses/{id}` | — | 200, 401, 403, 404 |
| POST | `/api/analyses` | multipart: `file` (obrigatório), `nickname` | 201, 400, 401, 409, 413 |
| PATCH | `/api/analyses/{id}` | `{nickname?, notes?}` | 200, 400, 401, 403, 404 |
| DELETE | `/api/analyses/{id}` | — | 204, 401, 403, 404 |

O que cada status significa no projeto:

| Status | Quando acontece |
|---|---|
| 200 OK | Leitura ou alteração bem-sucedida |
| 201 Created | Análise ou usuário criado; no upload, o cabeçalho `Location` aponta para a análise nova |
| 204 No Content | Exclusão ou logout bem-sucedidos (sem corpo) |
| 400 Bad Request | Dado inválido: arquivo ausente ou que não é PE, campos vazios ou longos demais, JSON malformado |
| 401 Unauthorized | Sem sessão válida, ou login com email/senha errados |
| 403 Forbidden | A análise existe, mas pertence a outro usuário |
| 404 Not Found | A análise não existe |
| 409 Conflict | O mesmo arquivo (mesmo SHA-256) já foi analisado pelo usuário; email já cadastrado |
| 413 Payload Too Large | Arquivo maior que 10 MB |
| 500 Internal Server Error | Erro inesperado no servidor (tratado globalmente em `Program.cs`) |

## Decisões técnicas

**Autenticação por sessão com cookie.** No login, o servidor gera um token aleatório de 256 bits (`RandomNumberGenerator`), guarda na tabela `sessoes` e envia ao navegador no cabeçalho `Set-Cookie`. O navegador devolve o cookie em toda requisição, e o servidor procura o token na tabela para saber quem é o usuário (`Auth.CurrentUserId`). Sem cookie, ou com um token que não está na tabela, as rotas respondem **401**. No logout, a sessão é apagada do banco, o que invalida o token mesmo que alguém o tenha copiado.

Atributos do cookie:
- `HttpOnly`: o JavaScript não consegue ler o cookie, o que protege contra roubo por XSS.
- `Secure`: o cookie só trafega por HTTPS.
- `SameSite=Strict`: o cookie não é enviado em requisições vindas de outros sites, o que protege contra CSRF.

**Senhas com BCrypt.** Só o hash é guardado (`Security/Passwords.cs`). O BCrypt gera um salt aleatório por senha e é lento de propósito (custo 11), o que dificulta ataques de força bruta. A mensagem de login errado é a mesma para "email não existe" e "senha errada", para não revelar quais emails estão cadastrados.

**HTTPS.** O Kestrel (o servidor web do ASP.NET) serve a aplicação em `https://localhost:5001` com o certificado de desenvolvimento do .NET, e `UseHttpsRedirection` redireciona `http://` para `https://`. O certificado é autoassinado: a conexão é criptografada com TLS, mas o navegador só confia nele depois que o certificado é importado no Windows.

**Validação no servidor.** Toda entrada é validada na API, independentemente do frontend: tamanho e tipo do arquivo, formato PE, campos obrigatórios e tamanhos máximos. Os erros voltam como **400** com mensagem clara. JSON malformado também vira 400 (`BadHttpRequestException`, em `Program.cs`).

**SQL injection.** Todas as consultas usam parâmetros (`@id` + `AddWithValue`); nenhum valor vindo do usuário é concatenado no SQL.

**XSS no frontend.** Todo texto vindo da API é inserido com `textContent`, nunca como HTML.

**Duplicatas.** O SHA-256 do arquivo identifica o conteúdo: o mesmo arquivo enviado duas vezes pelo mesmo usuário retorna **409**, garantido também pela restrição `UNIQUE (usuario_id, sha256)` no banco.

**Datas de compilação "impossíveis".** Executáveis recentes do Windows são compilados com *reproducible builds*: o campo `TimeDateStamp` guarda um hash do conteúdo, não a data real. Por isso algumas análises mostram datas como 2089; o parser lê o campo corretamente.

## Banco de dados

| Tabela | Colunas principais |
|---|---|
| `usuarios` | id, nome, email (único), senha_hash |
| `analises` | id, usuario_id, apelido, notas, nome_arquivo, sha256, tamanho, arquitetura, formato, tipo, subsistema, data_compilacao, entry_point, image_base, secoes (JSON), criado_em |
| `sessoes` | token, usuario_id, criado_em |