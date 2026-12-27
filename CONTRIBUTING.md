# Como contribuir

Achou um problema ou tem uma ideia? [Abra uma issue](https://github.com/andersonbellissimo/MyDockGlass/issues/new/choose). Para mudanças grandes, converse em uma issue antes de escrever o código.

## Compilar

Use o Windows 11. No PowerShell, dentro da pasta do projeto:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

O script usa o compilador do .NET Framework que já vem no Windows. Ele só aceita **C# 5**: nada de `$"..."`, `?.` ou `out var`.

Se o MyDockGlass estiver aberto a partir dessa pasta, encerre-o antes com `.\MyDockGlass.exe --sair`.

## Testar

Os testes gravam imagens e um resumo em texto na pasta indicada. A pasta `teste/` já fica fora do git.

| Comando | O que faz |
| --- | --- |
| `.\MyDockGlass.exe --render teste` | Desenha cada parte em imagens e lista os apps encontrados, sem abrir janelas |
| `.\MyDockGlass.exe --demo teste` | Abre a Calculadora e testa Dock, prévias, cliques e grade de apps |
| `.\MyDockGlass.exe --demo teste pastas` | Cria, renomeia e altera uma pasta da grade de apps |
| `.\MyDockGlass.exe --demo teste cliques` | Clica de verdade na grade e nos painéis e confere se o segundo clique fecha (move o mouse por uns 20 segundos) |
| `.\MyDockGlass.exe --demo teste idiomas` | Troca o idioma, desenha as telas em todos eles e aponta texto cortado ou sem tradução |
| `.\MyDockGlass.exe --demo teste paineis` | Abre o calendário e os controles e muda o volume em 2% por um instante |
| `.\MyDockGlass.exe --demo teste ajustes` | Mexe nos ajustes e mede a suavidade da grade de apps |

- Encerre o MyDockGlass antes de usar `--demo` e não mexa no computador até o teste terminar.
- O `--demo` não salva nada nos seus ajustes, mas esconde e mostra a barra do Windows.
- O teste de pastas procura os apps pelo nome e só funciona com o Windows em português.
- As imagens mostram a sua tela e os seus apps. **Confira antes de publicar.**

## Enviar a mudança

1. Compile e rode os testes da parte que você mudou.
2. Se a mudança aparece para quem usa, acrescente uma linha no [CHANGELOG.md](CHANGELOG.md).
3. Abra um pull request dizendo o que mudou e como você testou.

## Publicar uma versão

Só para quem mantém o projeto:

1. Coloque a versão nova no topo do `CHANGELOG.md`.
2. Crie a tag no `main` e envie: `git tag v0.1.0` e `git push origin v0.1.0`.

O GitHub compila, calcula o SHA-256 e publica a release. Uma tag com sufixo, como `v0.1.0-teste`, gera só um rascunho, que não aparece para o público.

## Traduções

Todos os textos ficam em `src/Lang.cs`, uma linha por texto e uma coluna por idioma, separadas por `|`. Para corrigir uma tradução, edite a coluna dela. Todo texto novo precisa de uma linha com todas as colunas; o `build.ps1` para se faltar alguma.
