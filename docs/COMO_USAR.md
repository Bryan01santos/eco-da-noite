# Eco da Noite: como usar o projeto

## Montar e jogar

1. No Unity, clique em **Eco da Noite > 1. Montar o jogo**.
2. A cena `MainMenu` abre sozinha. Aperte **Play (▶)**.

O montador cria os personagens, a história do capítulo 1, o mapa de fora, os interiores (pousada, andar de cima e casa do gerador), a trilha das araucárias, as luzes, a criatura e as cenas `MainMenu`, `Game` e `Ending`. Rodar de novo recria só as cenas: personagens, história e mapas em texto não são apagados.

## Controles

| Tecla | Ação |
|---|---|
| WASD ou setas | Andar |
| SHIFT | Correr (mais rápido, mas o Eco ouve de longe) |
| Mouse | Mirar a lanterna ou a câmera |
| F | Habilidade de quem está sendo controlado: a Lena liga/desliga a lanterna (a bateria dura **3 minutos** de luz acesa; cada par de pilhas devolve **90 s**); o Rafa tira uma foto com flash (o filme acaba) |
| E | Interagir: portas, examinar móveis, falar, pegar itens, gerador, pistas. Perto de um amigo: entregar itens ou, com a Bia, tratar um ferido |
| TAB | Trocar de personagem (Lena, Bia e Rafa; o Caio entra quando aceita guiar a Lena até o abrigo), depois que o grupo se divide |
| Clique, ESPAÇO ou ENTER | Avançar o diálogo (nas ações rápidas, apertar várias vezes) |
| ESC | Pausar: Continuar, Como jogar, Menu principal, Sair (funciona também com um diálogo aberto) |

**Atalhos de teste** (só no Play dentro do Unity, nunca no jogo exportado): F3 leva quem está sendo controlado à porta do quarto da Luana (andar de cima da pousada), F4 ao começo da trilha das araucárias, F5 leva quem está sendo controlado ao quarto do Seu Valdir, F6 à casa do gerador, F7 à caminhonete, F8 enche a lanterna (Lena) ou o filme (Rafa), F9 dá todos os itens do ato do gerador, F10 faz a criatura aparecer 4,5 m à frente (para testar a lanterna e o flash), F11 salva uma captura da tela em `Screenshots/`. O menu **Eco da Noite** tem ainda **5. Exportar projeto** (zip com `Assets`, `Packages` e `ProjectSettings` para o GitHub) e **6. Capturar tela do jogo** (com o Play ligado).

## Como o jogo funciona

- **Interface (05/12):** o menu inicial tem **Como jogar** (controles e dicas). **ESC** abre o menu de pausa. A dica **"E — ..."** aparece acima da cabeça de quem está sendo controlado. Durante os diálogos, a lista de itens some (o retrato aparece no mesmo canto). Se a Lena morre, a tela final mostra uma dica para a próxima tentativa e os outros aparecem como "Sem notícias".

- **Mapa em visão de cima** (tilemap). A personagem anda e a luz é feita com **Light 2D** do URP: luz global fraca (a lua), postes, janelas, fogueira e a lanterna em cone.
- **O Eco** é uma criatura física no mapa. Ele **ouve, mas não enxerga**: andar faz pouco barulho, correr faz muito. Perto demais, ele persegue. A **luz da lanterna** faz ele recuar. Se alcançar a Lena pela **primeira vez**, aparece uma ação rápida para se soltar (segunda chance): conseguindo, ela escapa **ferida** e o Eco é empurrado para longe; na segunda vez, ela morre. **Bordas vermelhas** na tela avisam que ele está perto (mais fortes quando está perseguindo).
- **Diálogos e decisões** aparecem por cima do mapa e pausam o jogo.
- **Efeito mariposa**: responder ou não à voz muda o comportamento do Eco. Descobrir jogando que a luz o afasta libera uma escolha nova no final.
- **Áreas**: a cena `Game` tem várias áreas lado a lado: o lado de fora (0 a 40 m), a pousada (a partir de x = 200), a casa do gerador (a partir de x = 240), o andar de cima da pousada (x = 280) e a trilha das araucárias (x = 320, ao ar livre, mais escura que o resto do mapa). Uma porta (tecla E) escurece a tela e leva o personagem para a outra área. Ao trocar de área mudam os limites da câmera, a luz ambiente, a neve (some dentro de casa), o fundo da câmera (preto dentro de casa) e o vento (abafado dentro de casa).
- **Dentro de casa o Eco não alcança**: ele só caça o personagem controlado quando está do lado de fora. Se perder o rastro na porta, ele vai até lá e depois volta a patrulhar. Um barulho (como o motor do gerador) continua atraindo o Eco mesmo com o personagem lá dentro.
- **O gerador fica dentro da casinha a nordeste.** Ligá-lo acende as luminárias da pousada e da casinha (a lareira da sala tem fogo de verdade e fica acesa no apagão).
- **O ato do gerador**: a tempestade queimou o fusível e carbonizou a vela. O Seu Valdir, zelador de cama no quarto dos fundos, ensina o conserto em três conversas. A chave do depósito está no casaco dele (cabideiro do hall); no depósito ficam o fusível (prateleira) e um pé de cabra (caixas); a vela nova está na caminhonete dele, no fim da estrada ao norte; a chave de vela está no armário com cadeado da casinha (sem o código, só arrombando: o barulho atrai o Eco). Com tudo na mão: chave geral, fusível, vela e a ação rápida de sempre. Quem trocar o fusível com a chave geral ligada leva choque e fica **ferido** (anda mais devagar).
- **Itens**: cada personagem carrega os seus. O canto de cima mostra os itens de quem está sendo controlado. Pegar um item ativa a flag `pegou_<id>` (ex.: `pegou_fusivel`). Para passar itens, chegue perto de um amigo e aperte E: **Entregar os seus itens**. Itens pessoais (o kit da Bia, as fotos do Rafa) ficam sempre com o dono.
- **O grupo se divide** logo depois do aviso da criatura: a Bia vai cuidar do Seu Valdir, o Rafa vai junto com a câmera e o Caio fica no fogo. A partir daí, **TAB** troca entre Lena, Bia e Rafa. Quem fica para trás espera parado onde foi deixado, com os itens e os ferimentos. O nome de quem está sendo controlado aparece no canto de cima, à direita.
- **O Eco caça quem está sendo controlado.** Com ele perseguindo, o TAB fica bloqueado. Se o Eco alcança a **Lena**, ela tem uma segunda chance (ação rápida); na segunda vez, o jogo acaba. Se alcança a **Bia** ou o **Rafa**, ele leva o amigo para a mata e o controle volta para a Lena. A **mochila** do amigo cai na neve, no lugar em que ele foi pego, brilhando: dentro está tudo o que ele carregava (menos os itens pessoais, como o kit da Bia e as fotos do Rafa). Qualquer personagem pode ir buscar (E), mas a criatura costuma rondar por ali.
- **Capítulo "O que a Luana viu" (opcional, 05/12)**: nada nele trava o caminho do gerador, e tudo o que acontece nele muda o final.
  - **Andar de cima da pousada** (`pousada_cima.txt`, em x = 280): a escada do hall sobe para um corredor com o quarto de hóspedes (pilhas), o banheiro e o **quarto da Luana**, trancado. Só a **Lena** sabe que a chave fica em cima do batente. Lá dentro: o **diário** (o abrigo velho, a briga das irmãs; a Lena escolhe guardar o diário ou deixá-lo aberto na escrivaninha), o **mural** com o mapa da trilha ("esquerda no tronco caído, direita na pedra grande, esquerda na placa quebrada"), a cama e o guarda-roupa. A luminária de pilha da Luana fica acesa no apagão.
  - **O Caio jogável**: depois da divisão do grupo, com alguma pista (diário, mural ou já ter entrado na trilha), a Lena fala com o Caio na fogueira: **"Pedir para o Caio guiar até o abrigo"**. Ele entra no TAB (`flagParaJogar` em `TrocaDePersonagem`), ilumina o chão com a tela do celular e conhece as bifurcações: em cada uma, **"Marcar o caminho com o cachecol"** deixa uma tira mostarda brilhando do lado certo, para quem vier depois. Se a criatura alcança o Caio, ela o fere e solta ("Você de novo? Você me deixou lá.").
  - **Trilha das araucárias** (`trilha.txt`, em x = 320, ao ar livre): a entrada fica no fim da estrada, ao norte, ao lado da câmera da Luana. Mata fechada, neblina densa e três bifurcações. O caminho errado (`TrilhaErrada`) faz andar em círculos: a tela escurece, o personagem volta para a bifurcação e o galho que estalou chama a criatura. **A criatura segue o grupo entre as áreas ao ar livre**: alguns segundos depois de o personagem controlado mudar de área (mais rápido se ela estava caçando), ela reaparece no ponto daquela área mais longe dele (`pontosDoEco` em `Area`).
  - **O abrigo velho**, no fim da trilha. **Lena**: entra, acha o cachecol vermelho e o pingente da Luana e ouve a voz na boca da toca (escolha com tempo): pegar o pingente e correr (ação rápida; falhando, ela se fere, mas leva o pingente; a criatura sai atrás), responder "Luana, é você?" (a criatura diz que não é a Luana: flag `sabe_que_nao_e_luana`) ou sair em silêncio (o pingente fica). **Rafa**: fotografa as marcas de mãos e acha o rolo de filme da Luana (a câmera volta a ter o filme cheio). **Caio**: volta ao lugar onde deixou a Luana e amarra o resto do cachecol na entrada.
  - **No final**: quem ouviu a criatura no abrigo pode gritar "Caio, não é a Luana! Ela mesma me disse!" no ataque final, e a tela final ganha frases do diário, do pingente, da foto do abrigo e do cachecol do Caio.
- **Bia (primeiros socorros)**: a primeira visita dela ao Seu Valdir é cuidar da perna. **Analgésico**: ele continua acordado. **Sedativo**: ele conta de uma vez o que falta (fusível, vela, chave de vela)... menos o cuidado com a chave geral, e dorme. Quem consertar depois leva choque. O **kit** (uso único) pode ir para a perna do Seu Valdir ou ficar guardado para tratar quem se ferir (chegue perto do ferido com a Bia e aperte E).
- **Rafa (câmera)**: F tira uma foto (6 no filme). O flash cega o Eco por 4,5 s (a lanterna: 2,5 s). Algumas coisas só aparecem no clarão: o **código riscado ao lado do cadeado** (abre o armário sem barulho) e a **própria criatura** (a foto vira prova).
- **Final**: com o gerador ligado, quem chegar à fogueira reúne o grupo. Se a Bia ou o Rafa morreram antes, o final muda (sem o Rafa, a criatura vem pelo Caio).
- **Os amigos conversam de verdade**: perto de um amigo parado, **E** abre uma conversa que muda conforme o momento da história. A Bia lembra do Seu Valdir, avisa do sedativo e trata quem chegar ferido até ela (o kit); o Rafa explica que o flash revela o código do cadeado e comenta a foto da criatura; o Caio dá **conselhos** (onde fica a casinha, o casaco, a estrada para a caminhonete, o armário) e, com todas as peças e sem a dica do Seu Valdir, lembra do cuidado com a **chave geral** (evita o choque).
- **Decisão: a confissão do Caio** (só com a Lena, depois de achar a câmera da Luana ou voltar da estrada velha com a vela): ele conta que deixou a Luana sozinha na trilha. **Perdoar** (ele dá as pilhas reserva: +90 s de lanterna), **confrontar** ou **exigir que ele conte à polícia**. Muda o ataque final pelo Caio (perdoado ou com a promessa, a Lena pode gritar "não é a Luana!" e ele resiste à voz; confrontado, ele hesita e puxar ele fica mais difícil) e o epílogo.
- **Decisão: o rádio da caminhonete** (depois de pegar a vela): chamar ajuda ou voltar em silêncio. Quem chama ouve a voz da Luana no rádio e tem 7 segundos: **responder** faz a criatura caçar, vindo direto para a caminhonete; **desligar** é seguro. Quem chamou e não respondeu ganha o resgate no epílogo.
- **Caminhonete**: a área do E cobre a caminhonete inteira (dá para pegar a vela chegando pela estrada, do lado da cabine). Depois que o Seu Valdir fala da vela, um **brilho** pulsa na caçamba. Ao pegar a vela ou a chave de vela, quem joga diz o que falta e o **objetivo muda sozinho**.
- **Noite no escuro**: as peças de quem a criatura levou ficam na mochila caída na neve, então o conserto continua possível. Mesmo assim, a qualquer momento, a Lena pode **falar com o Caio** na fogueira e desistir do gerador: o grupo espera o amanhecer em volta do fogo e o ataque final acontece sem luz. Nenhuma peça perdida deixa o jogo sem saída.
- **Tela final**: o título vem do gerador e de quem sobreviveu ("Todos viram o amanhecer", "Nem todos voltaram", "A noite inteira no escuro", "A Lena não viu o amanhecer", "A montanha venceu"). Quem terminou ferido aparece como "Sobreviveu, ferida/ferido". Embaixo, até 6 frases contam o que as escolhas causaram: o gerador, o destino do Seu Valdir (remédio e kit), os ferimentos e o kit, a foto da criatura, a voz, a câmera da Luana e o que descobriram sobre a luz e o flash. As frases ficam em `MontarJogo.Cenas.cs` (lista `epilogos`); frases do mesmo grupo se excluem.

## Onde fica cada coisa

| Pasta | O que tem |
|---|---|
| `Assets/Scripts/Personagens` | `Personagem` (quem é o personagem controlado: `Personagem.Ativo`), `ControlePersonagem` (andar, correr, mirar, passos, ajuda nas portas, mais devagar se ferido; parado vira "estátua" que ninguém empurra), `TrocaDePersonagem` (TAB, reunir o grupo na fogueira), `HabilidadeLanterna` (lanterna e bateria), `HabilidadeCamera` (flash e filme do Rafa), `Inventario` (itens de cada personagem, entregar itens), `OuvidoDoJogador` (o som segue o personagem controlado) |
| `Assets/Scripts/Mundo` | `Area` e `Areas` (lado de fora e interiores), `Porta` (leva para outra área), `PortaTrancada` (abre com uma flag, um item ou só com um personagem: a porta do quarto da Luana), `TrilhaErrada` (caminho errado que faz andar em círculos), `MostrarComFlag` (objetos que aparecem com uma flag: as tiras do cachecol), `InteracaoBase` (base de tudo que usa a tecla E: só o mais próximo responde), `InteracaoPorEtapa` (um objeto que reage diferente conforme a história: o Seu Valdir, o gerador, o armário, os amigos...), `Fotografavel` (o que só aparece no flash do Rafa) |
| `Assets/Scripts/Gameplay` | `InimigoEco` (a criatura), `Interativo` (examinar e falar), `ZonaGatilho`, `ItemPilha`, `CameraSegue`, `LuzTremulante`, `AnimadorSprite`, `GameDirector` (liga história e mapa; mortes pelo Eco), `AtalhosDeTeste` (F5 a F10 no editor) |
| `Assets/Scripts/Story` | `DialogueNode`, `CharacterData`, `ItemData` (um item), `Condicao` e `Consequencia` (listas no Inspector: "tem o item X", "dar item", "ferir", "objetivo", "entregar itens", "controlar"...) |
| `Assets/Scripts/UI` | Menu (com a tela Como jogar), `MenuPausa` (ESC), `VinhetaPerigo` (bordas vermelhas quando o Eco está perto), tela final, neve da interface, `InventarioUI` (itens no canto da tela) e `HudPersonagem` (quem está sendo controlado, ferimento, dica do TAB, filme da câmera) |
| `Assets/Scripts/Dialogue` | `DialogueManager`: diálogo, escolhas, cronômetro, ação rápida, aviso da mariposa |
| `Assets/Scripts/Story` | `DialogueNode` e `CharacterData` (dados da história e dos personagens) |
| `Assets/Scripts/Core` | `GameManager` (troca de cena com fade) e `GameState` (flags e mortes) |
| `Assets/Scripts/Editor` | O montador automático, dividido por assunto: `MontarJogo.cs` (menu, recursos, mapas), `.Historia.cs` (personagens e nós), `.Cenas.cs` (menu e final), `.Interface.cs` (HUD e diálogo), `.Exterior.cs` (o lado de fora), `.Interiores.cs` (pousada e casa do gerador), `.AtoGerador.cs` (itens, Seu Valdir e o conserto), `.Grupo.cs` (Lena, Bia e Rafa jogáveis, divisão do grupo, ajuda entre amigos, mortes, chegada ao final), `.Luana.cs` (capítulo "O que a Luana viu": andar de cima, quarto da Luana, trilha das araucárias e abrigo velho). `GerarChao` e `GerarInterior` pintam os chãos; `MontarVisual` cuida de luz e pós-processamento; `ExportarProjeto` gera o zip para o GitHub e as capturas de tela |
| `Assets/Data/Mapas` | **Os mapas em texto**: `exterior.txt`, `pousada_terreo.txt`, `pousada_cima.txt`, `casa_gerador.txt`, `trilha.txt` (cada um começa com a legenda das letras) |
| `Assets/Data/Story/Luana` | Os nós do capítulo "O que a Luana viu": quarto (`q`), diário (`d`), mural (`m`), cama e roupas (`c`, `g`), o Caio guia (`cg`), trilha e bifurcações (`t`, `b`), abrigo (`ab`, `al` Lena, `ar` Rafa, `ac` Caio), o Caio pego (`pc`) |
| `Assets/Data/Story/Interiores` | Textos de examinar dos interiores (lareira, estante, banheiro...) |
| `Assets/Data/Story/AtoGerador` | Os nós do ato do gerador: conversas do Seu Valdir, gerador, armário, casaco, depósito, caminhonete |
| `Assets/Data/Story/Grupo` | Os nós do grupo: divisão (`div_`), ajuda entre amigos (`amg_`), mortes da Bia e do Rafa (`pego_`), chegada à fogueira e variações do final (`fim_`) |
| `Assets/Data/Itens` | Os itens (chave do depósito, fusível, vela de ignição, chave de vela, pé de cabra, kit de primeiros socorros, foto do armário, foto da criatura) |
| `Assets/Data/Story/Capitulo1` | Os nós da história, numerados na ordem |
| `Assets/Art` | Sprites dos personagens (Characters), pixel art do mapa ainda provisória (Tiles, Props), retratos e ilustrações |

A pasta `Assets/Data/Story/Demo` é da versão antiga (só diálogo) e pode ser apagada.

## Visual do mapa

O montador deixa o mapa mais bonito sem mudar a proporção (1 letra do `MAPA` = 1 metro):

- **Chão em alta definição** (`GerarChao.cs`): o chão é pintado a partir do `MAPA`, com 64 pixels por metro. Neve e trilha usam as texturas de `Assets/Art/Chao`, com bordas suaves entre elas; o lago congelado e o rochedo são pintados por código. A imagem fica em `Assets/Art/Gerado/chao_mapa.png` e é refeita sozinha quando o `MAPA` muda.
- **Pós-processamento** (`MontarVisual.cs`): brilho nas luzes, vinheta, cor fria com mais contraste e granulado de filme. Os valores ficam em `Assets/Data/Visual/PosProcessamento.asset` e dá para ajustar no Inspector.
- **Sombras projetadas**: árvores, pedras, construções e os amigos fazem sombra na luz da lanterna, dos postes e da fogueira.
- **Sombra oval** embaixo de pessoas, árvores e objetos, para nada parecer flutuando.
- **Partículas**: fumaça na chaminé da pousada, faíscas na fogueira e neblina baixa (aparece mais na luz da lanterna).

- **Relevo (normal maps)** (`GerarNormais.cs`): cada imagem de objeto, personagem e do chão ganha um mapa de relevo gerado automaticamente (em `Assets/Data/Normais`). Com ele, a lanterna, a fogueira e os postes iluminam o lado do objeto virado para a luz. É refeito sozinho quando uma imagem muda.
- **Sombra da lua**: tudo projeta uma sombra comprida para baixo e à direita (a lua está no alto, à esquerda). A dos personagens acompanha a animação.
- **Feixe da lanterna**: a luz aparece no ar e as árvores cortam o feixe (luz e sombra volumétricas). Fogueira e postes têm um halo leve.
- **Neve no mapa**: os flocos caem no mundo e brilham quando passam pela lanterna e pelos postes.
- **Detalhes vivos**: pegadas da Lena e do Eco na neve (somem com o tempo), vapor da respiração da Lena, lanterna balançando com os passos, um poste com defeito piscando perto da trilha e árvores balançando com o vento.
- **Cor de cinema**: sombras azuladas e luzes quentes (split toning), tonemapping neutro e balanço de branco frio.

O chão e as sombras ficam na camada de desenho `Chao`, embaixo de todo o resto. O montador cria essa camada sozinho.

## Mudar os mapas

Os mapas ficam em `Assets/Data/Mapas`, um arquivo de texto por lugar (cada letra é 1 metro; a primeira linha é o topo; linhas começando com `//` são comentários e cada arquivo explica as suas letras no começo). Depois de editar, rode **Eco da Noite > 1. Montar o jogo** de novo. Se um arquivo for apagado, o montador cria de novo com o mapa padrão.

- `exterior.txt`: `.` neve, `=` trilha, `~` lago congelado (dá para andar; o gelo range e o Eco ouve de mais longe), `#` rochedo, `T` pinheiro, `A` araucária, `r` pedra. Pousada, casa do gerador, fogueira, postes e personagens são posicionados em `MontarJogo.Exterior.cs`.
- `pousada_terreo.txt` e `casa_gerador.txt`: `#` parede, `J` parede com **janela** (o luar entra por ela e faz um leque azul no chão, mesmo no apagão), `K` parede com **quadro**, `.` madeira, `,` cerâmica, `;` cimento, `_` porta para fora, `D` porta trancada (depósito), `o` luminária de teto, `u` passadeira (tapete de corredor), e uma letra para cada móvel (`L` lareira, `Z` cama do zelador, `G` gerador, `S` escada...). A letra marca o canto de baixo à esquerda do móvel. Janela e quadro só aparecem em parede que tem chão logo abaixo. Deixe as portas entre cômodos com **2 letras de largura** (o personagem tem 0,6 m).

Dentro de casa, chão e paredes são pintados a partir do mapa (`GerarInterior.cs`, **128 pixels por metro**, o dobro do lado de fora), com a frente das paredes aparecendo embaixo delas e o chão mais escuro nos cantos. Onde o piso é cimento (casa do gerador, depósito), a frente da parede é de tábuas (`parede_face_rustica`).

O que deixa os interiores mais vivos (tudo feito pelo montador):
- **Móveis com volume**: a arte tem luz vinda do alto à esquerda, cantos chanfrados e sombra embaixo; além disso cada móvel ganha relevo (normal map), então a lanterna ilumina o lado certo dele.
- **Sombras dos móveis**: a base de cada móvel faz sombra no chão com as luminárias, o luar e a lanterna (menos a lareira, o criado-mudo e a escada, que têm luz própria ou são grandes demais).
- **Luar nas janelas** (`J`): luz azul fria apontando para dentro da casa, com um facho fraco no ar.
- **Lampião do Seu Valdir**: uma chama tremendo no criado-mudo, acesa a noite toda (não depende do gerador).
- **Poeira no ar**: pontinhos que só aparecem onde há luz (no facho da lanterna, no luar, perto das luminárias).
- **Pilhas extras**: uma no depósito da pousada e outra na casa do gerador.

## Trocar a arte provisória

Salve a imagem nova **com o mesmo nome** por cima da provisória.

- **Objetos do mapa** (`Props`): **100 pixels por metro**, fundo transparente, base do objeto encostada na borda de baixo. Hoje: pousada 680 px de largura (6,8 m), casa do gerador 400 px (4 m), gerador 140 px, fogueira 130 px, pinheiro 360 px de altura, araucária 520 px de altura. Poste, tronco, rocha, pilhas e câmera ainda são a pixel art provisória (aumentada).
- **Textura do chão** (`Chao/neve.png` e `Chao/trilha.png`): imagem quadrada que se repete sem emenda; cada repetição ocupa 6 x 6 metros no mapa. O chão é repintado sozinho ao rodar o montador.
- **Personagens** (`Characters/<id>`): fundo transparente, pés encostados na borda de baixo. Pessoas com 175 px de altura (ficam com 1,5 m no mapa), o Eco com 260 px (2,5 m). O tamanho é aplicado sozinho quando a imagem entra no projeto (script `ImportarArte`); para mudar, ajuste `RegraDaPasta` em `MontarJogo.cs`. São 3 quadros por direção: `lena_baixo_0.png` (parada), `lena_baixo_1.png` e `lena_baixo_2.png` (passos), e o mesmo para `esquerda`, `direita` e `cima`. Todos os quadros de um personagem devem ter o mesmo tamanho, para ele não "tremer" ao andar. Opcional: `_3` (passagem, corpo mais alto), `_4` e `_5` (meio dos passos 1 e 2) deixam a caminhada mais fluida, com um ciclo de 8 quadros; a Lena e o Eco já têm. O tronco deve ficar no centro da imagem em todos os quadros.

- **Ícones dos itens** (`Itens/<id>.png`): quadrados de 128 px, fundo transparente. Hoje são provisórios, gerados por código.
- **Caminhonete** (`Props/caminhonete.png`): 100 pixels por metro, como os outros objetos do mapa (4,7 m de comprimento = 470 px).
- **Interiores**: texturas de chão e parede em `Interiores/Texturas` (`madeira`, `ceramica`, `cimento`: quadradas de 256 px, repetem sem emenda, cada repetição cobre 2 x 2 m; `parede_topo` 128 px = 1 x 1 m; `parede_face` e `parede_face_rustica` 128 x 96 px; `janela` e `quadro` 128 x 96 px **com fundo transparente**, desenhados por cima da frente da parede). Móveis em `Interiores/Moveis`, **128 pixels por metro**, vistos de cima em 3/4, base encostada na borda de baixo (ex.: o sofá tem 2,4 m, então 308 px de largura; a passadeira `tapete_corredor` tem 4 m = 512 px). As imagens atuais foram geradas por código e podem ser trocadas pela arte do grupo com o mesmo nome e tamanho.

Depois de trocar imagens, rode **Eco da Noite > 1. Montar o jogo** para o Unity aplicar as configurações de importação.

Retratos dos diálogos: `Assets/Art/Portraits/<id>_<expressao>.png`, depois **Eco da Noite > 2. Atualizar retratos**.

Ilustrações em tela cheia (aparecem atrás do diálogo): `Assets/Art/Backgrounds`. Quais nós usam cada uma está na tabela `ILUSTRACOES` em `MontarJogo.cs`; depois de mudar, rode **Eco da Noite > 3. Aplicar ilustrações, sons e cenas na história**.

A pasta `Referencias` (fora de `Assets`) guarda as folhas de personagem e a referência da criatura. Elas não entram no jogo: servem de base para desenhar os sprites em pixel art.

## Escrever mais história

1. Em `Assets/Data/Story`, botão direito > **Create > Eco da Noite > Nó de diálogo**.
2. Preencha falante (vazio = narrador), expressão e texto. **Fundo** é opcional (ilustração em tela cheia).
3. Ligue em **Proximo** ou monte **Escolhas**. Proximo vazio = o diálogo fecha e volta para o mapa.
4. Campos úteis: **Ativar Flag**, **Se Tiver Flag / Entao Ir Para**, **Flag Necessaria**, **Tempo Limite**, **Tem Acao Rapida**, **Matar Personagem**, **Eh Final**, e **Evento** (`apagao`, `luzes_voltam`, `eco_patrulha`, `eco_cacando`, `barulho_gerador`, `flash` (clarão da câmera), `objetivo:Texto`).
5. **Cena Antes** (opcional): uma cena no mapa que acontece antes da fala, com o diálogo escondido. `eco_ataca:<personagem>` (ex.: `eco_ataca:rafa`): o Eco sai da escuridão, vai até o amigo e o arrasta para a mata (mortes do final, tabela `CENAS` em `MontarJogo.cs`). `eco_leva:<personagem>`: o Eco, que acabou de alcançar o amigo controlado, arrasta ele para a mata (mortes da Bia e do Rafa durante o jogo). Evento `reunir_grupo`: todos os vivos aparecem em volta da fogueira, e a Lena volta a ser controlada.
6. Para um objeto abrir o nó: adicione **Interativo** e um Collider2D com **Is Trigger**. Para uma área: **ZonaGatilho**.
7. Os textos de examinar dos interiores estão na tabela `EXAMINAR` em `MontarJogo.Interiores.cs`. O montador só cria o nó se ele ainda não existir: depois disso, editem direto em `Assets/Data/Story/Interiores`.
8. **Condições e consequências**: cada nó tem a lista **Consequencias** (dar ou tirar item, ferir, curar, matar, flag, objetivo, evento) e cada escolha tem **Condicoes** (a opção só aparece se valerem; ex.: "tem o pé de cabra") e **Consequencias**.
9. **Objeto que muda com a história**: use `InteracaoPorEtapa`. Cada etapa tem condições, o texto da dica e um nó; vale a primeira etapa da lista cujas condições são verdadeiras.
10. **Ato do gerador e grupo**: até a entrega, o montador **reescreve** os nós de `Assets/Data/Story/AtoGerador` e `Assets/Data/Story/Grupo` a cada montagem. Para mudar um texto, mudem em `MontarJogo.AtoGerador.cs` ou `MontarJogo.Grupo.cs`. Depois de 30/11, `ReescreverAtoGerador = false` passa a proteger as edições feitas no Inspector.
11. **Fala de quem joga**: marque **Fala Quem Joga** no nó quando a fala é de quem estiver sendo controlado (ex.: "E o código do cadeado?"). No texto, `{nome}` vira o nome de quem joga e `{guria}` vira "guria" ou "guri" (campo **Tratamento** da ficha do personagem).
12. **Desvios**: lista testada antes de mostrar o nó. Se as condições de um desvio valem, o jogo vai direto para o destino dele (vazio = fecha o diálogo). Ex.: a chegada à fogueira desvia para "Ninguém fala do Rafa" quando o Rafa morreu.

## Caminho para a apresentação

Menu > Iniciar > abertura na fogueira > **responder à voz** > casinha do gerador: o motor não pega > pousada: o Seu Valdir explica o fusível > chave no casaco do hall > depósito: fusível e pé de cabra > Seu Valdir: a vela e a chave de vela > caminhonete ao norte (o Eco caça; apontar a lanterna faz ele recuar) > casinha: arrombar o armário (barulho) > Seu Valdir: o cuidado com a chave geral > gerador: chave geral, fusível, vela e ação rápida > sair rápido (o motor atraiu o Eco) > voltar para a fogueira > escolha com tempo (aparece a opção da lanterna) > tela final.

Para mostrar a consequência do choque, pule a terceira conversa do Seu Valdir (ou escolha "Trocar o fusível" mesmo sabendo da chave geral): a Lena fica ferida e anda mais devagar até o fim.

**Noite no escuro**: depois da divisão, TAB para o Rafa > F9 (o Rafa fica com as peças) > F10 e ande na direção da criatura: ela leva o Rafa e, com ele, as peças > aviso "Uma peça do gerador se perdeu" > Lena fala com o Caio na fogueira > "A gente espera o amanhecer aqui" > a criatura vem pelo Caio > tela "A noite inteira no escuro".

**Com o grupo (efeito borboleta entre personagens)**: depois da divisão, TAB para a **Bia** > pousada > cuidar do Seu Valdir > **sedativo** (ele conta onde estão as peças e dorme) > guardar o kit > TAB para o **Rafa** > casinha > foto do armário com o flash (aparece 3-1-7) > abrir o armário com o código, sem barulho > entregar a chave de vela à Lena > com a Lena, juntar o resto e consertar: sem a dica da chave geral, **choque** > TAB para a Bia > tratar a Lena com o kit > ligar o gerador > fogueira.

**Caminhonete e decisões novas**: depois da divisão, fale com a Bia, o Rafa e o Caio (falas conforme o momento; "Pedir um conselho" ao Caio) > F7 (lado da cabine: o E aparece) > "Procurar na caçamba" > o rádio: "Chamar ajuda" > a voz > responder (a criatura vem; aponte a luz) ou desligar > volte à fogueira > fale com o Caio: a confissão > perdoar (+90 s de lanterna), confrontar ou exigir a verdade.

Dica: a bateria dura 3 minutos de luz. Desligue a lanterna (F) onde há luz (lareira, lampião, luar nas janelas) para sobrar bateria para a volta; há pilhas na mata, no depósito da pousada e na casa do gerador.

Jogue de novo escolhendo **ficar em silêncio** para mostrar a outra consequência.

**Capítulo "O que a Luana viu"**: depois da divisão, com a Lena: F3 (porta do quarto da Luana) > E (a chave no batente) > ler o diário na escrivaninha (guardar ou deixar) > examinar o mural > F7 e desça a estrada até a fogueira > "Pedir para o Caio guiar até o abrigo" > TAB até o Caio > F4 > nas três bifurcações, "Marcar o caminho com o cachecol" (esquerda, direita, esquerda) > abrigo: "Voltar ao abrigo" > TAB até a Lena > F4 e siga as tiras do cachecol > "Entrar no abrigo" > responder à voz (a criatura não é a Luana) > ação rápida para fugir com o pingente. Para ver o caminho errado, pegue a direita na primeira bifurcação.

## Trilha sonora e efeitos

Os sons ficam em `Assets/Resources/Audio` e são achados **pelo nome do arquivo**. Para trocar, salve o novo com o mesmo nome (`.wav`, `.ogg` ou `.mp3`) e apague o antigo.

**Variações:** um som pode ter várias versões numeradas: `passos_gelo1`, `passos_gelo2`, `passos_gelo3`... (até 12). O jogo sorteia uma a cada vez, sem repetir a anterior. Para ter mais variação, basta adicionar `passos_gelo5.ogg` na pasta, sem mexer em código.

**Volume:** os sons do pacote novo foram nivelados por família (todos os passos com o mesmo volume entre si, todas as corujas iguais etc.), com as pontas de silêncio cortadas, convertidos para `.ogg` mono. O volume final de cada um no jogo é ajustado no código (ex.: passos andando 0,55, correndo 0,9). Se um som novo ficar alto demais, abaixe o arquivo no Audacity em vez de mudar o código.

**Sons no mapa (3D):** galhos, coruja, gelo, poste e os passos do Eco tocam de um ponto do mapa: ficam mais baixos com a distância e vêm do lado certo (esquerda/direita).

| Arquivo | Quando toca |
|---|---|
| `mus_menu` | Menu inicial |
| `amb_vento` | Vento no mapa, o tempo todo |
| `mus_tensao` | Enquanto o Eco caça ou persegue |
| `mus_final` | Tela final |
| `amb_fogueira` | Perto da fogueira (mais alto quanto mais perto) |
| `gerador_motor` | Perto do gerador, depois de ligado |
| `coracao` | Acelera quando o Eco se aproxima |
| `passos_neve`, `passos_trilha1-4`, `passos_gelo1-4` | Passos da Lena; muda com o chão embaixo dela |
| `gelo_range1-4` | Às vezes, ao pisar no lago; e sozinho quando a Lena está perto do lago |
| `respiracao` | Respiração calma da Lena (contínua, bem baixa) |
| `respiracao_correndo1-4` | Ofegante enquanto corre e uns segundos depois |
| `respiracao_eco_proximo1-4` | Pânico quando o Eco está a menos de 7 m (tem prioridade) |
| `lanterna_click`, `lanterna_falha`, `pilhas` | Tecla F; chiado com a bateria quase no fim; pegar pilhas |
| `amb_rajada1-4`, `galho_estalo1-4`, `amb_coruja1-4` | Rajadas de vento, galhos estalando em volta (sustos falsos), coruja ao longe; em momentos aleatórios |
| `poste_zumbido`, `poste_falha` | Poste com defeito da trilha: zumbido perto dele; estalo quando pisca (param no apagão) |
| `eco_passos1-4`, `eco_respira1-3`, `eco_uivo1-2` | Passadas pesadas do Eco; respiração quando ele caça perto; uivo quando começa a caçar e de vez em quando ao longe |
| `eco_sussurro`, `eco_grito`, `eco_arrasta1-2` | Sussurros do Eco; quando a lanterna o acerta; quando ele arrasta um amigo |
| `ui_texto1-4`, `ui_relogio1-4` | Tique das letras do diálogo; relógio da escolha com tempo (acelera no fim) |
| `susto`, `apagao`, `gerador_partida`, `gerador_falha`, `camera_pegar`, `camera_flash` | Momentos da história (tabela `SONS` em `MontarJogo.cs`) |
| `mariposa`, `ui_clique` | Aviso do efeito mariposa; botões e ação rápida |

Nos nós da história, o campo **Evento** aceita `som:nome` (toca um efeito) e `musica:nome` (troca a música; `musica:` vazio = silêncio).

Onde achar sons: Freesound (filtre por licença CC0), Pixabay, Kenney e OpenGameArt. Anotem autor e licença de cada som nos créditos. Sugestão: gravem o sussurro "Lena..." com alguém do grupo e tratem no Audacity (eco e tom mais grave).

## Créditos

Desenvolvido por Bryan Abner Santos e Guilherme Benjamim Sordi (aparece no canto inferior direito do menu; texto em `CriarCenaMenu`, no `MontarJogo.cs`).

Fontes IM Fell English (Igino Marini), Spectral (Production Type) e Press Start 2P (CodeMan38), licença SIL Open Font License (arquivos em `Assets/Fonts`).
Sons provisórios: sintetizados para o projeto, sem amostras de terceiros. Pacote de sons novo: preparado pelo grupo (anotem aqui a origem e a licença de cada um).
