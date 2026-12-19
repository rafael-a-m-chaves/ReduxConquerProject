# Guia: rodando o servidor Redux (Conquer 5065) no Windows

Este guia monta um servidor **local** (só no seu PC) usando:

- **Servidor:** este repositório (Redux, C# .NET 6 + MySQL)
- **Cliente:** Conquer Online 5065/5069, em `D:\Conquer5065\conquer-online-v5069`
- **Loader:** [ConquerLoader](https://github.com/OpenConquerOrg/ConquerLoader), que faz o cliente conectar no seu PC

> Os caminhos abaixo supõem que o repositório foi clonado em `D:\Conquer5065\ReduxConquerProject`. Troque pelos seus se forem diferentes.

---

## 0. Sobre o cliente 5069 (leia antes)

O Redux foi feito para o **cliente 5065**. O seu é o **5069**, um patch menor que saiu logo depois do 5065.

O que eu verifiquei no código do servidor:
- O servidor **não confere a versão do cliente**. Ele não vai recusar o 5069 por causa do número.
- O login (senha com RC5) e a criptografia do jogo (Blowfish + troca de chaves DH) são as mesmas da linha 5065. Elas só mudaram em patches bem posteriores (por volta do 5100+ e 5500+).

O que **não** dá para garantir sem testar: o 5069 pode ter algum pacote ou item a mais (`itemtype.dat`, efeitos, um NPC novo) que o servidor não conhece. O provável é funcionar normalmente, no máximo com algum detalhe visual estranho.

**Se o login travar** depois de escolher o servidor, ou o jogo fechar ao entrar no mapa, o problema provavelmente é a versão. A saída é arrumar o cliente **5065 exato** (veja os links no [guia de downloads](https://github.com/rafael-a-m-chaves/Conquer5065)).

Para conferir a versão: abra `D:\Conquer5065\conquer-online-v5069\version.dat` no Bloco de Notas. Ele deve mostrar `5069`.

---

## 1. Instalar os programas

| Programa | Para quê | Onde baixar |
|---|---|---|
| **Visual Studio 2022 Community** | Compilar o servidor | https://visualstudio.microsoft.com/pt-br/vs/community/ (na instalação, marque **"Desenvolvimento para desktop com .NET"**) |
| **.NET 6 SDK (x86)** | O servidor é .NET 6 e precisa rodar em 32 bits | https://dotnet.microsoft.com/pt-br/download/dotnet/6.0 (baixe o **x86** além do x64) |
| **MySQL Server 8** (ou MariaDB) | Banco de dados | https://dev.mysql.com/downloads/installer/ |
| **HeidiSQL** (opcional) | Ver e editar o banco com interface gráfica | https://www.heidisql.com/download.php |

Na instalação do MySQL:
- Escolha a autenticação **"Use Legacy Authentication Method"**. O driver antigo do servidor se dá melhor com ela.
- Defina uma senha para o usuário `root` e anote.

---

## 2. Criar o banco de dados

O arquivo `ReduxConquerEmulator/ReduxConquerEmulator.sql` já cria o banco **`redux`** com todas as tabelas, NPCs, monstros e itens.

**Pelo HeidiSQL:** conecte no `localhost` com o usuário `root`, vá em *Arquivo → Executar arquivo SQL…* e escolha o `ReduxConquerEmulator.sql`.

**Pelo terminal** (Prompt de Comando):
```bat
cd D:\Conquer5065\ReduxConquerProject\ReduxConquerEmulator
"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p < ReduxConquerEmulator.sql
```

### Sua conta de jogo
O banco já vem com contas de teste, como `pro4never` / `testtest`. Para criar a sua (com permissão de GM, que é `5`), rode no HeidiSQL:
```sql
USE redux;
INSERT INTO accounts (Username, Password, Permission) VALUES ('rafael', 'suasenha', 5);
```
O usuário e a senha precisam ter **de 4 a 16 letras ou números**, sem espaço nem acento. A senha fica guardada em texto puro. Por isso, não use uma senha que você usa em outro lugar.

---

## 3. Compilar o servidor

1. Abra `ReduxConquerEmulator\ReduxConquerEmulator.sln` no Visual Studio.
2. Na barra de cima, troque a plataforma de **Any CPU** para **x86**. Isso é obrigatório: as DLLs de criptografia (OpenSSL) são de 32 bits.
3. Clique em *Compilação → Compilar Solução* (Ctrl+Shift+B).

O executável vai sair em:
```
ReduxConquerEmulator\ReduxConquerEmulator\bin\x86\Debug\net6.0\
```
Vou chamar essa pasta de **pasta do servidor** daqui em diante.

---

## 4. Copiar os arquivos que o servidor precisa

O servidor procura os dados **na pasta onde ele roda**, e a compilação não copia esses arquivos sozinha. Copie para a **pasta do servidor**:

| De | Para (dentro da pasta do servidor) |
|---|---|
| `ReduxConquerEmulator\Resources\ini\` (a pasta inteira) | `ini\` |
| `ReduxConquerEmulator\Resources\map\` (a pasta inteira, com `tinymap\`) | `map\` |
| `ReduxConquerEmulator\Libs\7z.dll` | `7z.dll` |

### OpenSSL (DLLs nativas)
A biblioteca `ManagedOpenSsl.dll` precisa de duas DLLs nativas de **32 bits** do OpenSSL 1.0.x, que **não vêm no repositório**:
- `libeay32.dll`
- `ssleay32.dll`

Coloque as duas na pasta do servidor. Elas costumam vir junto com fontes antigas de Conquer (procure "libeay32 ssleay32 32 bit 1.0.2"). Se o servidor fechar com o erro `Unable to load DLL 'libeay32'`, é isso que está faltando.

---

## 5. Primeira execução (configuração)

Rode o `ReduxConquerEmulator.exe` pela **pasta do servidor**. Na primeira vez, ele faz estas perguntas:

| Pergunta | Responda |
|---|---|
| `Please type a valid IPv4 Address` | `127.0.0.1` (só você jogando, no mesmo PC) |
| `Please type a server name` | Um nome **sem espaços**, como `Redux`. **Anote**, porque o loader precisa do mesmo nome. |
| `Please type a valid database name` | `redux` |
| `Please type a valid database username` | `root` |
| `Please type a valid database password` | a senha do MySQL |

Ele cria dois arquivos com o nome do seu PC (`NOMEDOPC.ini` e `NOMEDOPC.cfg.xml`). Para mudar alguma coisa depois, edite esses arquivos ou apague os dois para responder tudo de novo.

O `NOMEDOPC.ini` fica assim:
```ini
[GENERAL]
SERVER_NAME=Redux
GAME_IP=127.0.0.1
LOGIN_PORT=9958
GAME_PORT=5816
```

Quando aparecer **`Redux Ready to log in`**, o servidor está no ar.

Se o Firewall do Windows perguntar, permita o acesso. As portas usadas são **9958** (login) e **5816** (jogo).

---

## 6. Configurar o ConquerLoader

1. Baixe a versão pronta em https://github.com/OpenConquerOrg/ConquerLoader/releases (ou em https://conquerloader.com).
2. Extraia **dentro da pasta do cliente**: `D:\Conquer5065\conquer-online-v5069\`.
3. Abra o `ConquerLoader.exe` e adicione um servidor:
   - **Nome do servidor:** o mesmo nome que você deu no passo 5 (ex.: `Redux`)
   - **IP / Host:** `127.0.0.1`
   - **Login Port:** `9958`
   - **Game Port:** `5816`
   - **Versão do cliente:** `5065` (ou `5069`, se ele aceitar)
4. Inicie o jogo **pelo loader**, não pelo `Conquer.exe` direto.

No 5065/5069, o loader usa o `CLHook.dll` (modo legado) para trocar IP e nome do servidor. Você não precisa editar o `Server.dat`.

---

## 7. Entrar no jogo

Faça login com a conta do passo 2 e crie o personagem. Com permissão de GM (`5`), você tem acesso aos comandos de GM, que estão em `ReduxConquerEmulator/ReduxConquerEmulator/Commands.cs`.

---

## Problemas comuns

| Sintoma | Causa provável |
|---|---|
| O servidor fecha ao iniciar, com erro de MySQL ou NHibernate | Banco não importado, ou senha/usuário errados no `NOMEDOPC.cfg.xml` |
| `FileNotFoundException: ini/...` ou erro de mapa | Faltou copiar `ini\` e `map\` para a pasta do servidor (passo 4) |
| `Unable to load DLL 'libeay32'` | Faltam as DLLs do OpenSSL, ou o servidor foi compilado como x64 em vez de x86 |
| O cliente diz "servidor em manutenção" ou não conecta | Servidor fechado, porta bloqueada no firewall ou IP/porta errados no loader |
| Login aceito, mas trava na lista de servidores | O nome do servidor no loader é diferente do `SERVER_NAME` |
| Entra, mas o jogo fecha ou os itens aparecem errados | Diferença entre o 5069 e o 5065 (veja a seção 0) |
