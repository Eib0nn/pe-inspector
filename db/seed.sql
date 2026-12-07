-- usuário demo. Email: demo@peinspector.local  senha: demo123
-- hash PBKDF2-SHA256.
INSERT OR IGNORE INTO usuarios (id, nome, email, senha_hash) VALUES
  (1, 'Usuário Demo', 'demo@peinspector.local',
   'PBKDF2-SHA256$100000$rE1/xknx98/UqEXXBnaJOg==$wuIvFjpPOHXSPItLJPXpf46+paNbwQiN7fd0Q36nXAQ=');

INSERT OR IGNORE INTO analises
  (id, usuario_id, apelido, notas, nome_arquivo, sha256, tamanho, arquitetura, formato, tipo,
   subsistema, data_compilacao, entry_point, image_base, secoes)
VALUES
  (1, 1, 'Exemplo: programa de console', 'Análise de exemplo do seed', 'exemplo.exe',
   '0000000000000000000000000000000000000000000000000000000000000001', 54272,
   'x64', 'PE32+', 'EXE', 'Console', '2025-03-10 14:22:05', '0x14C0', '0x140000000',
   '[{"nome":".text","tamanhoVirtual":31208,"tamanhoNoArquivo":31232,"permissoes":"R-X"},{"nome":".data","tamanhoVirtual":512,"tamanhoNoArquivo":512,"permissoes":"RW-"},{"nome":".rdata","tamanhoVirtual":9840,"tamanhoNoArquivo":10240,"permissoes":"R--"}]');