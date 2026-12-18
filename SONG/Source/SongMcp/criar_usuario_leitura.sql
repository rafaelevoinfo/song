/*
  Cria um usuário Firebird somente leitura para o servidor MCP do SONG (Firebird 3 ou superior).
  Rode conectado ao banco do SONG como SYSDBA, por exemplo:
    isql -user SYSDBA -password <senha> localhost:C:\SONG\SONG.FDB -i criar_usuario_leitura.sql

  Troque a senha abaixo antes de rodar.
  Obs.: o Firebird não tem GRANT SELECT por coluna; a coluna PESSOA.SENHA
  continua bloqueada pela validação do próprio servidor MCP.
*/
create or alter user MCP_LEITURA password 'TROQUE_ESTA_SENHA';
commit;

set term ^ ;
execute block as
  declare variable nome varchar(63);
begin
  for select trim(rdb$relation_name) from rdb$relations
      where coalesce(rdb$system_flag, 0) = 0
      into :nome
  do
    execute statement 'grant select on "' || :nome || '" to user MCP_LEITURA';
end^
set term ; ^
commit;
