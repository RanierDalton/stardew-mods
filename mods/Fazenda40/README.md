# Fazenda 4.0

Mod de Stardew Valley inspirado na agricultura 4.0: sensores leem a fazenda, e os aparelhos reagem por
redes de energia e de dados.

*A Stardew Valley mod about smart farming: sensors, solar power and data networks. In-game text is
available in English and Portuguese.*

![Painel, sensor e lâmpada ligados por fios](docs/rede.png)

> **Versão 0.1.0, protótipo.** Testado no Stardew Valley 1.6.15 com SMAPI 4.5.2.
> O multiplayer ainda não foi testado.

## Itens

As receitas são liberadas no nível 6 de cultivo.

| Item | Receita | O que faz |
|---|---|---|
| Placa de Circuito | 1 barra de ouro, 2 quartzos refinados | Peça usada nos aparelhos |
| Fio Elétrico (10) | 1 barra de cobre | Leva energia |
| Cabo de Dados (10) | 1 barra de ferro, 1 quartzo refinado | Leva leituras e avisos |
| Painel de Campo | 5 quartzos refinados, 2 barras de ferro, 1 barra de cobre | Gera 3 de energia no sol, 1 na chuva e nada à noite |
| Sensor de Solo | 1 placa, 1 barra de cobre | Avisa quando há planta sem água em uma área de 9×9. Gasta 1 |
| Lâmpada de Sinal | 1 placa, 1 quartzo de fogo | Acende quando recebe um aviso. Gasta 1 |

## Como funciona

- Os fios ficam enterrados e passam por baixo de qualquer coisa. Um quadrado aceita os dois tipos.
- Fios e aparelhos se conectam aos quatro vizinhos, nunca na diagonal.
- Se a rede gasta mais energia do que gera, ela cai inteira.
- O sensor só avisa se tiver energia.

## Controles

| Ação | Comando |
|---|---|
| Colocar fio | botão esquerdo com o fio na mão (segure para puxar vários) |
| Retirar fio | botão direito com o mesmo tipo de fio na mão |
| Mostrar ou esconder os fios | F7 (opção `MostrarFios` no `config.json`) |
| Ver a energia da rede | passar o mouse sobre um aparelho com os fios visíveis |

## Planejado

**Próxima versão: a fazenda decide**

| Item | Receita | O que faz |
|---|---|---|
| Acumulador | 1 placa, 3 baterias, 5 barras de ferro | Guarda a energia que sobra |
| Controlador | 4 placas, 2 baterias, 1 barra de irídio | Guarda regras, como "terra seca e sem chuva amanhã: regar" |
| Irrigador Inteligente | 1 aspersor de irídio, 2 placas, 2 barras de irídio, 1 bateria | Rega uma área de 9×9 quando o controlador manda. Nível 10 de cultivo |

Decisões já tomadas:

- O irrigador é o ápice da progressão. A vantagem dele é a área, sem adubo nem outro bônus.
- Os aparelhos avançados levam bateria; as peças e os sensores, não.
- São dois fios, energia e dados. A conexão sem fio vem depois, com uma antena.

**Mais adiante:** sensores de colheita pronta, de máquina parada e de animal sem comida; antena; painel
geral no computador da fazenda.

## Desenvolvimento

- [`Rede.cs`](Rede.cs): o cálculo das redes, sem depender do jogo.
- [`Aparelhos.cs`](Aparelhos.cs): lê o mundo e mostra o estado dos aparelhos.
- [`Fiacao.cs`](Fiacao.cs): guarda os fios no save.
- [`Itens.cs`](Itens.cs): itens, receitas e imagens.
- [`ModEntry.cs`](ModEntry.cs): controles e tela.

Para testar a lógica das redes sem abrir o jogo:

    dotnet run --project testes/Fazenda40.Testes

Na compilação de desenvolvimento (Debug), o comando `fazenda_teste` no console do SMAPI entrega os itens.
