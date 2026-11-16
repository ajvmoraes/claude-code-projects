# VEIVO SSH — Windows

App nativo para Windows 11 (WPF/.NET 8) para cadastrar servidores SSH e conectar
com um clique, com terminal embutido na própria janela — mesmo conceito dos
apps de macOS (`ssh-launcher/`) e iPhone/iPad (`veivo-ssh-mobile/`).

## Aviso importante sobre este build

Este projeto foi **escrito e compilado inteiramente num Mac** (o SDK do .NET
permite compilar/publicar `.exe` de Windows a partir do macOS). Isso significa
que a compilação foi verificada (`dotnet build`/`publish` sem erros), mas
**a execução real nunca foi testada num Windows de verdade** — não há como
rodar um `.exe` do Windows num Mac. As partes mais prováveis de precisar de
ajuste na primeira execução real são o ConPTY (spawning do `ssh.exe`) e a
integração com o WebView2. Teste num Windows 11 antes de considerar pronto.

## Funcionalidades (mesmo conceito das outras plataformas)

- Cadastro de servidores: nome, host, porta, usuário, grupo, notas, favoritos.
- Autenticação por chave SSH (caminho do arquivo, igual ao Mac) ou senha
  (guardada com DPAPI do Windows — liga a criptografia à conta do usuário,
  equivalente ao Keychain do macOS).
- Clique no servidor → abre aba com terminal SSH real: o app roda o
  `ssh.exe` que já vem no Windows 11 (`C:\Windows\System32\OpenSSH\ssh.exe`)
  dentro de um **ConPTY** (pseudo-console do Windows), renderizado com
  **xterm.js** (mesma biblioteca do terminal do VS Code) num WebView2.
- Múltiplas sessões em abas simultâneas.
- Preferências de fonte/cor do terminal.
- Exportar/Importar num único `.json` — **compatível com os apps de Mac e
  iPhone/iPad**: um backup exportado em qualquer uma das três plataformas
  pode ser importado em qualquer outra (mesmo formato de arquivo, mesma
  criptografia AES-GCM + PBKDF2 para senhas).

## Como rodar

O `.exe` publicado (`dist/VeivoSSH.exe`, ~164MB) é **autocontido**: não
precisa instalar .NET nem nada além do próprio Windows 11 (que já vem com o
WebView2 Runtime de fábrica). Baixe/copie o arquivo pro Windows e dê
duplo-clique.

O Windows pode mostrar um aviso do SmartScreen ("Windows protegeu seu PC")
por não ser um app assinado por um certificado de desenvolvedor pago — clique
em "Mais informações" → "Executar assim mesmo".

## Como recompilar

Precisa do [.NET 8 SDK](https://dotnet.microsoft.com/download) (ou mais
recente) instalado — no Mac ou no Windows, ambos funcionam:

```bash
cd veivo-ssh-windows
dotnet publish -r win-x64 -c Release
```

Gera `bin/Release/net8.0-windows/win-x64/publish/VeivoSSH.exe`.

## Arquitetura

```
veivo-ssh-windows/
  Models/SSHServer.cs              – mesmo modelo de dado do Mac/iOS (nomes de campo
                                      no JSON combinam para compatibilidade de backup)
  Storage/
    ServerStore.cs                 – lista de servidores em %AppData%\VeivoSSH\servers.json
    CredentialStore.cs             – senhas via DPAPI (Windows.Security/ProtectedData)
    CryptoService.cs               – AES-256-GCM + PBKDF2, mesmo algoritmo do Mac/iOS
    ExportImportService.cs / BackupDocument.cs – backup/restore, formato compartilhado
    TerminalAppearance.cs          – preferências de fonte/cor (JSON em %AppData%)
  Terminal/
    ConPty/                        – P/Invoke do ConPTY (CreatePseudoConsole, etc.)
                                      e o processo `ssh.exe` filho
    TerminalHostControl.xaml(.cs)  – WebView2 hospedando xterm.js, ponte com o ConPTY
  Views/                           – janelas de servidor, preferências, exportar/importar
  MainWindow.xaml(.cs)             – janela principal (barra lateral + abas)
  wwwroot/                         – xterm.js/css + terminal.html (a página do WebView2)
```

## Limitações conhecidas

- Digitação automática de senha (ao detectar prompt `password:`/`senha:`) é
  melhor esforço, igual ao Mac — não cobre MFA nem prompts customizados.
- `.exe` sem assinatura de desenvolvedor Windows — vai disparar o aviso do
  SmartScreen; para distribuir para várias pessoas sem esse aviso seria
  necessário um certificado de assinatura de código.
