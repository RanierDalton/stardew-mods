# Linha Tensa

Mod de Stardew Valley que troca o minigame de pesca por uma briga com o peixe: recolha a linha
quando ele descansa e alivie quando ele dispara, sem deixar a linha arrebentar nem afrouxar.

*A Stardew Valley mod that replaces the fishing minigame with a line-tension fight, controlled by the
mouse wheel or by rotating the right stick. In-game text is available in English and Portuguese.*

![Tela da pescaria](docs/pescaria.png)

> **Versão 0.1.0, protótipo.** Testado no Stardew Valley 1.6.15 com SMAPI 4.5.2, com mouse.
> O controle, o multiplayer e os torneios de pesca ainda não foram testados.

## Controles

| Ação | Mouse e teclado | Controle |
|---|---|---|
| Recolher a linha | roda para baixo, ou S | girar o analógico direito no sentido horário |
| Dar linha | roda para cima, ou W | girar no sentido anti-horário |
| Inclinar a vara | A / D | analógico esquerdo ou direcional |

As teclas seguem as de movimento configuradas no jogo.

## Como funciona

- **Tensão** (barra grande): sobe quando o peixe dispara e quando você recolhe. No limite, a linha
  arrebenta em menos de um segundo; frouxa por 3 segundos, o peixe escapa.
- **Fôlego** (barra azul): cansado, o peixe puxa menos. Ele cansa mais rápido com a linha firme e se
  recupera se ela afrouxar.
- **Seta:** incline a vara para esse lado, contra o peixe, para aliviar a linha.
- **Linha:** o peixe também escapa se levar a linha toda.
- **Tesouro:** mantenha a tensão firme por 5 segundos, somados ao longo da briga.
- **Pescaria perfeita:** no máximo 1 segundo somado no vermelho e nunca mais de 1,5 segundo com a linha frouxa.

A força do peixe vem da dificuldade dele no jogo, e o ritmo, do comportamento dele (arisco, calmo,
mergulhador ou flutuante). Nível de pesca e itens que aumentam a barra original facilitam a briga.
A experiência, a qualidade e a entrega do peixe continuam a cargo do jogo.

## Instalar

1. Instale o [SMAPI](https://smapi.io) 4.5 ou mais recente.
2. Compile o mod, como explicado no [README do projeto](../../README.md).
3. Abra o jogo pelo SMAPI.

## Configurar

O `config.json` aparece na pasta do mod depois da primeira execução.

| Opção | Padrão | O que faz |
|---|---|---|
| `Ativado` | `true` | Com `false`, usa o minigame original |
| `Dificuldade` | `1.0` | Multiplica a força dos peixes, de 0.1 a 3 |
| `InverterScroll` | `false` | Troca o sentido da roda do mouse |

## Limitações conhecidas

- Mods que também alteram o minigame de pesca (`BobberBar`) podem entrar em conflito.
- Acessórios que mudam outras regras do minigame original, como a Boia de Armadilha, ainda não têm efeito na briga.

## Desenvolvimento

- [`Briga.cs`](Briga.cs): as regras da briga, sem depender do jogo.
- [`PescariaNoJogo.cs`](PescariaNoJogo.cs): controles, sons, tela e resultado.
- [`ModEntry.cs`](ModEntry.cs): liga o mod ao jogo com Harmony.

Para conferir o equilíbrio com milhares de pescarias simuladas:

    dotnet run -c Release --project testes/LinhaTensa.Simulacao

Na compilação de desenvolvimento (Debug), o comando `pesca_teste [nível]` no console do SMAPI dá uma
vara, muda o nível de pesca e leva você à praia. Use em um save de teste, porque o nível fica salvo.
