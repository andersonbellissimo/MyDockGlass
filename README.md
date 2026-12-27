# MyDockGlass

Dock para Windows 11 inspirado no macOS, com barra superior e grade de apps, em um único `.exe`, sem instalador e sem dependências.

![Dock com zoom sobre um ícone](docs/dock.png)

![Grade de apps com uma pasta](docs/grade.png)

![Janela de ajustes](docs/ajustes.png)

## Baixar

1. Baixe o `MyDockGlass.exe` na [página de Releases](https://github.com/andersonbellissimo/MyDockGlass/releases/latest).
2. Coloque-o em uma pasta sua, porque os ajustes ficam em um arquivo ao lado dele.
3. Abra com dois cliques. A barra do Windows continua no lugar até você escolher escondê-la nos ajustes.

**O Windows pode mostrar um aviso.** O programa não tem assinatura digital, então o SmartScreen pode dizer "editor desconhecido". Se você confia no arquivo, clique em **Mais informações > Executar assim mesmo**. Se o Controle de Aplicativo Inteligente do Windows 11 estiver ligado, ele pode bloquear o programa sem dar essa opção.

Para saber se o arquivo é o mesmo que foi publicado, compare o SHA-256 dele com o que está na release:

```powershell
Get-FileHash .\MyDockGlass.exe
```

Prefere não usar um `.exe` pronto? [Compile do código](#compilar-do-código).

## Requisitos

- **Windows 11 de 64 bits.** Foi feito e testado na versão 24H2, com um monitor.
- **Windows 10:** não foi testado. Pode abrir, mas alguns efeitos e botões dependem do Windows 11.
- **Vários monitores:** o Dock e a barra superior aparecem só no principal.
- **Idioma:** a interface está só em português.

## Como encerrar e recuperar a barra do Windows

Encerre em **Ajustes > Geral > Encerrar**. A barra do Windows volta como estava.

> **A barra do Windows sumiu?** Isso pode acontecer se o MyDockGlass for fechado à força enquanto ela está escondida. Abra o MyDockGlass de novo e encerre pelo menu, ou reinicie o computador.

## O que tem

- **Dock:** zoom ao passar o mouse, ícones arredondados, fundo de vidro com as cores do papel de parede, apps abertos e Lixeira.
- **Prévias:** pare o mouse em um app aberto para ver a janela ao vivo.
- **Barra superior:** app ativo, CPU e memória, rede, bateria, busca e relógio.
- **Idiomas:** português, inglês, espanhol, francês, alemão, italiano, russo, chinês simplificado e japonês. Segue o idioma do Windows ou o que você escolher em Ajustes → Geral.
- **Painéis:** calendário no relógio e controles de rede, Bluetooth, volume e brilho. O brilho só aparece em telas que aceitam esse controle, como as de notebooks.
- **Grade de apps:** seus programas em tela cheia, com busca e pastas. Ferramentas internas do Windows e atalhos de programas removidos ficam de fora.
- **Ajustes:** uma janela para mudar tudo, com efeito na hora.

O MyDockGlass não acessa a internet nem envia dados.

## Como usar

| Para | Faça |
| --- | --- |
| Abrir os ajustes | Abra o `MyDockGlass.exe` de novo ou clique com o botão direito no fundo do Dock |
| Chamar o Dock escondido | Encoste o mouse na borda de baixo da tela |
| Abrir a grade de apps | Clique no primeiro ícone do Dock |
| Fixar um app | Na grade de apps, clique com o botão direito no app e escolha **Adicionar ao Dock** |
| Criar uma pasta | Na grade de apps, arraste um app sobre outro e digite o nome |
| Tirar da pasta | Arraste o app para fora dela |
| Abrir com o Windows no lugar da barra | **Ajustes > Geral**, primeira opção |
| Ver o calendário | Clique no relógio da barra superior |
| Mudar som, rede ou Bluetooth | Clique no ícone de rede ou de controles da barra superior |
| Reordenar | Arraste os ícones fixados ou use **Ajustes > Apps no Dock** |
| Abrir outra janela do app | Clique com o botão do meio no ícone |

### Onde ficam os arquivos

Os ajustes ficam no `mydockglass.ini`, ao lado do `.exe`. Ao ligar o início com o Windows, o programa se copia para `%LOCALAPPDATA%\Programs\MyDockGlass` e passa a rodar de lá.

- **Atualizar essa cópia:** na pasta do `.exe` novo, rode `.\MyDockGlass.exe --instalar`. Seus ajustes continuam, mas o comando também liga o início com o Windows e esconde a barra.
- **Remover:** desligue o início com o Windows nos ajustes, encerre o MyDockGlass e apague o `.exe` e essa pasta.

## Compilar do código

Não precisa instalar nada: o script usa o compilador que já vem no Windows. No PowerShell, dentro da pasta do projeto:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Isso cria o `MyDockGlass.exe`. Para mexer no código e testar, veja [CONTRIBUTING.md](CONTRIBUTING.md). As novidades de cada versão estão no [CHANGELOG.md](CHANGELOG.md).

| Arquivo | Conteúdo |
| --- | --- |
| `src/Core.cs` | Funções do Windows, configuração, ícones, lista de janelas e início do programa |
| `src/Dock.cs` | Dock: zoom, cliques, arrastar e menus |
| `src/Glass.cs` | Fundo de vidro a partir do papel de parede |
| `src/AppGrid.cs` | Grade de apps: busca, pastas, arrastar e animação |
| `src/Lang.cs` | Textos e traduções |
| `src/Flyouts.cs` | Painéis de calendário e de controles |
| `src/Panels.cs` | Prévias, barra superior e testes |
| `src/Settings.cs` | Janela de ajustes |

## Licença

[MIT](LICENSE). Projeto independente, sem afiliação com a Apple ou a Microsoft. macOS e Windows são marcas dos respectivos donos.

## English summary

MyDockGlass is a dock for Windows 11 inspired by macOS, with a top bar and a full-screen app grid. It has icon magnification, live window previews, app folders, and an option to replace the Windows taskbar. It is a single portable `.exe` with no installer or dependencies, written in C# and WPF. Download it from [Releases](https://github.com/andersonbellissimo/MyDockGlass/releases/latest) or build it with `build.ps1`, which uses the compiler that ships with Windows. The app is unsigned, so SmartScreen may warn you, and its interface is currently in Portuguese only. This is an independent project, not affiliated with Apple or Microsoft.
