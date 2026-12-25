# 10 – Aplicativo Mobile (SongMobile – Android)

App FireMonkey para uso em campo pela equipe de coleta de sementes, funcionando **offline** com banco local **SQLite** e sincronização com o SongServer.

## 1. Banco local (SQLite)
| Tabela | Campos |
|--------|--------|
| `CONFIG` | Data da última sincronização, host interno e externo do servidor, ID do aparelho, login, senha |
| `ESPECIE` | ID (do servidor), Nome |
| `MATRIZ` | ID local, ID_SERVER, Espécie, Nome, Latitude, Longitude, Endereço, Foto, flag `SYNC` |
| `LOTE` | Espécie, Nome, Quantidade, Data |
| `LOTE_MATRIZ` | Lote ⇄ Matriz |

## 2. Telas e funcionalidades
* **Principal**: abas **Matrizes** e **Lotes** com listas e botão **Adicionar**; abrir um item para editar.
* **Matriz**: Nome, Espécie, Endereço, **Latitude/Longitude via GPS** ("Pegar localização"), **Tirar foto** (câmera), **Ver no mapa** (abre mapa com as coordenadas).
* **Lote (coleta)**: Espécie, Nome, Quantidade, Data, **Matrizes** vinculadas (somente da mesma espécie; adicionar nova matriz ou vincular existente). Exige aparelho registrado.
* **Configurações**: endereço interno e externo do SONG Server, login/senha do SONG, identificação do aparelho; **Registrar aparelho** (nome + IMEI → `fpuRegistrarAparelhoExterno` → `ID_APARELHO`); **Limpar sincronização**.
* **Sincronização**: conecta (tenta host interno e depois externo) e executa em thread:
  1. **Espécies** – `fpuSincronizarEspecies(dataUltimaSync)` (servidor → mobile).
  2. **Matrizes** – `fpuSincronizarMatrizes(dataUltimaSync, matrizesLocais)` (bidirecional; evita duplicidade se a conexão caiu antes do retorno; fotos não retornam para economizar tráfego).
  3. **Lotes** – `ppuSincronizarLotes(dataUltimaSync, lotes)` (mobile → servidor): cria `LOTE_SEMENTE` com `ID_COLETA` único (idempotente), pessoa coletora = usuário logado, e vínculos `LOTE_SEMENTE_MATRIZ`.
  Ao final grava a data da última sincronização e mostra *toast* de sucesso.

## 3. Requisitos para a versão Web
O fluxo de campo (offline + GPS + câmera) deve ser preservado, p.ex. via PWA com armazenamento local ou app nativo consumindo a nova API. A idempotência por `ID_COLETA` deve ser mantida.
