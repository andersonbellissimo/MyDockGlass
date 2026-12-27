# DockMac

Dock, barra superior e Launchpad no estilo do macOS para o Windows 11. É um único `.exe`, sem instalação e sem dependências.

![Dock](docs/dock.png)

## O que tem

- **Dock:** zoom ao passar o mouse, ícones arredondados, fundo de vidro com as cores do papel de parede, apps abertos e Lixeira.
- **Prévias:** pare o mouse em um app aberto para ver a janela ao vivo.
- **Barra superior:** app ativo, CPU e memória, rede, bateria, busca e relógio.
- **Launchpad:** seus programas em tela cheia, com busca e pastas. Ferramentas internas do Windows e atalhos de programas removidos ficam de fora.
- **Ajustes:** uma janela para mudar tudo, com efeito na hora.

![Ajustes](docs/ajustes.png)

## Como compilar

Não precisa instalar nada: o script usa o compilador que já vem no Windows. No PowerShell, dentro da pasta do projeto:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Isso cria o `DockMac.exe`. Abra com dois cliques. Antes de compilar de novo, encerre o programa com `.\DockMac.exe --sair`.

## Como usar

| Para | Faça |
| --- | --- |
| Abrir os ajustes | Abra o `DockMac.exe` de novo ou clique com o botão direito no fundo do Dock |
| Chamar o Dock escondido | Encoste o mouse na borda de baixo da tela |
| Fixar um app | No Launchpad, clique com o botão direito no app e escolha **Adicionar ao Dock** |
| Criar uma pasta | No Launchpad, arraste um app sobre outro e digite o nome |
| Tirar da pasta | Arraste o app para fora dela |
| Abrir com o Windows no lugar da barra | **Ajustes > Geral**, primeira opção |
| Reordenar | Arraste os ícones fixados ou use **Ajustes > Apps no Dock** |
| Abrir outra janela do app | Clique com o botão do meio no ícone |
| Encerrar | **Ajustes > Geral > Encerrar** |

Os ajustes ficam no arquivo `dock.ini`, ao lado do `.exe`.

Ao ligar o início com o Windows, o programa se copia para `%LOCALAPPDATA%\Programs\DockMac` e passa a rodar de lá. Para atualizar essa cópia depois de compilar, mantendo os ajustes, use `.\DockMac.exe --instalar`.

**A barra do Windows sumiu?** Isso pode acontecer se o DockMac for fechado à força. Abra-o de novo e encerre pelo menu, ou reinicie o computador.

## Código

| Arquivo | Conteúdo |
| --- | --- |
| `src/Core.cs` | Funções do Windows, configuração, ícones, lista de janelas e início do programa |
| `src/Dock.cs` | Dock: zoom, cliques, arrastar e menus |
| `src/Glass.cs` | Fundo de vidro a partir do papel de parede |
| `src/Launchpad.cs` | Launchpad: busca, pastas, arrastar e animação |
| `src/Panels.cs` | Prévias, barra superior e testes |
| `src/Settings.cs` | Janela de ajustes |

Testes, que não alteram a sua configuração:

- `DockMac.exe --render pasta` gera imagens de cada parte.
- `DockMac.exe --demo pasta` abre a Calculadora e testa Dock, prévias, cliques e Launchpad com um cursor simulado.
- `DockMac.exe --demo pasta pastas` testa as pastas do Launchpad.
- `DockMac.exe --demo pasta ajustes` testa os ajustes e mede a suavidade do Launchpad.
