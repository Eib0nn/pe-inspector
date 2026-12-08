-- usuários de exemplo (hash BCrypt):
--   demo@peinspector.local   senha: demo123
--   outro@peinspector.local  senha: outro123   (403)
INSERT OR IGNORE INTO usuarios (id, nome, email, senha_hash) VALUES
  (1, 'Usuário Demo', 'demo@peinspector.local',
   '$2a$11$htUfFncb/NBqpEOnP3xpmexNuzLtjzYFpm2BZvEtZvvfrsbVIcV8i'),
  (2, 'Outro Usuário', 'outro@peinspector.local',
   '$2a$11$CKE0/ptzWOzXyZROHeEVCeIVoo2/aBsrP5XNxc6EScqCElYP1ZEoW');

INSERT OR IGNORE INTO analises
  (id, usuario_id, apelido, notas, nome_arquivo, sha256, tamanho, arquitetura, formato, tipo,
   subsistema, data_compilacao, entry_point, image_base, secoes)
VALUES
  (1, 1, 'Exemplo: programa de console', 'Análise de exemplo do seed', 'exemplo.exe',
   '0000000000000000000000000000000000000000000000000000000000000001', 54272,
   'x64', 'PE32+', 'EXE', 'Console', '2025-03-10 14:22:05', '0x14C0', '0x140000000',
   '[{"name":".text","virtualSize":31208,"rawSize":31232,"permissions":"R-X"},{"name":".data","virtualSize":512,"rawSize":512,"permissions":"RW-"},{"name":".rdata","virtualSize":9840,"rawSize":10240,"permissions":"R--"}]'),
  (2, 2, 'Análise do outro usuário', '', 'outro.dll',
   '0000000000000000000000000000000000000000000000000000000000000002', 20480,
   'x86', 'PE32', 'DLL', 'GUI', '2024-11-02 09:15:40', '0x1A30', '0x10000000',
   '[{"name":".text","virtualSize":8120,"rawSize":8192,"permissions":"R-X"},{"name":".reloc","virtualSize":356,"rawSize":512,"permissions":"R--"}]');