# Mods de Stardew Valley

| Mod | O que faz |
|---|---|
| [Linha Tensa](mods/LinhaTensa) | Troca o minigame de pesca por uma briga com tensão de linha, controlada pela roda do mouse ou pelo analógico |
| [Fazenda 4.0](mods/Fazenda40) | Sensores, energia solar e redes de dados para a fazenda (protótipo) |
| [Primeiro Mod](mods/PrimeiroMod) | Exemplo mínimo: F6 mostra o dia, a hora e a sorte |

## Requisitos

- Stardew Valley 1.6.15
- [SMAPI](https://smapi.io) 4.5 ou mais recente, instalado na pasta do jogo
- SDK do .NET 10 (os mods têm como alvo `net6.0`, a versão usada pelo jogo)

## Compilar

Com o jogo fechado:

    dotnet build mods/LinhaTensa -c Release

O build encontra a pasta do jogo sozinho e copia o mod para `Mods`. Depois, abra o jogo pelo SMAPI.

## Organização

- `mods/`: uma pasta por mod.
- `testes/`: testes e simulações que rodam fora do jogo.
- `terceiros/` e `mods-teste*/`: clones e instalações locais, fora do Git.
