# RPG 3D (nome provisório)

Jogo RPG 3D para Windows, projeto pessoal de aprendizado. Combate no estilo WoW: câmera em terceira pessoa, alvo selecionado (tab-target), barra de habilidades com cooldowns, ataque automático e recurso por classe. Ambientação de fantasia medieval.

## Stack
- Godot 4.8 (.NET) com C# (.NET 10). Sem GDScript.
- Renderizador Forward+.

## Escopo do MVP
- Uma vila fechada: uma casa, 3 ou 4 árvores e inimigos em volta das árvores.
- Uma classe jogável: guerreiro, com recurso fúria (começa em 0, sobe ao causar e receber dano, decai fora de combate) e 3 habilidades.
- NPC na casa dá uma quest de "mate N inimigos"; o jogador cumpre e volta para entregar.
- Inimigos mortos reaparecem após alguns segundos. O jogador, ao morrer, reaparece na casa sem penalidade.
- Botão Salvar no menu (um slot) e Continuar na tela inicial.
- Fora do MVP (não implementar sem pedido): mago, assassino, XP/níveis, itens, mais áreas.

## Arquitetura
- Regras de jogo (vida, dano, cooldown, recurso, quest, save) em classes C# puras em `scripts/Core/`, sem depender de nós do Godot, para serem fáceis de entender e testar.
- Nós e cenas do Godot em `scripts/Game/` e `scenes/`, chamando as regras do Core.
- Classes e habilidades definidas por dados (Resources `.tres` ou classes de definição), para que o mago e o assassino entrem depois sem reescrever o sistema. O recurso (fúria, mana, energia) é um sistema único com regras por classe.
- Assets de terceiros em `assets/` com um `assets/CREDITS.md` (nome do pack, autor, licença, link).

## Controles (estilo WoW)
- WASD: mover. Botão direito do mouse segurado: girar a câmera e o personagem. Roda do mouse: zoom.
- Clique esquerdo em um inimigo: selecionar alvo. Tab: próximo inimigo mais próximo. Esc: limpar alvo ou abrir o menu.
- 1, 2, 3: habilidades. E: interagir com NPC.
- Todas as ações cadastradas no Input Map do projeto, nunca teclas fixas no código.

## Convenções
- Interface do jogo em português brasileiro. Código, nomes de arquivos e commits em inglês.
- Validação antes de cada commit: `dotnet build` sem erros nem warnings novos. Se houver testes em `tests/`, `dotnet test` passando.
- Commits pequenos e descritivos. Ao final de cada tarefa, diga em poucas linhas o que eu devo testar ao apertar Play no Godot.
- Eu (o dono) não tenho experiência com Godot: quando usar um conceito novo do Godot (nó, sinal, Resource, cena instanciada), explique em uma frase no resumo final.
