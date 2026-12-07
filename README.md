# Eco da Noite

**Terror narrativo em 2D, com visão de cima, feito em Unity 6.**
Uma nevasca na Serra Catarinense, uma pousada sem luz e uma criatura que imita a voz de quem você perdeu. Sobreviva até o amanhecer.

Projeto prático da disciplina de Desenvolvimento de Jogos Digitais (UNAERP).
Desenvolvido por **Bryan Abner Santos** e **Guilherme Benjamim Sordi**.
Repositório: https://github.com/Bryan01santos/eco-da-noite
**Jogar (Windows):** https://bryan01santos.itch.io/eco-da-noite

![Menu principal](docs/screenshots/01_menu.jpg)

---

## Sumário

- [Sobre o jogo](#sobre-o-jogo)
- [Capturas de tela](#capturas-de-tela)
- [Como clonar, abrir e rodar](#como-clonar-abrir-e-rodar)
- [Como gerar o executável (build)](#como-gerar-o-executável-build)
- [Controles](#controles)
- [Mecânicas](#mecânicas)
- [Estrutura do projeto](#estrutura-do-projeto)
- [Arquitetura](#arquitetura)
- [Tecnologias](#tecnologias)
- [Ferramentas de teste](#ferramentas-de-teste)
- [Histórico de versões](#histórico-de-versões)
- [Créditos](#créditos)

---

## Sobre o jogo

Morro da Geada, 22h. Pela segunda vez em décadas, neva. Há um ano, na primeira nevasca, **Luana** desapareceu na trilha das araucárias. Hoje, a irmã dela, **Lena**, reuniu os amigos **Caio**, **Rafa** e **Bia** em volta de uma fogueira em frente à pousada da família. As luzes se apagam, e da mata uma voz chama: *"Lena... me ajuda..."*.

O jogador controla a Lena (e, quando o grupo se divide, também a Bia e o Rafa) para consertar o gerador da pousada com a ajuda do zelador, **Seu Valdir**, enquanto foge do **Eco**: uma criatura que **não enxerga, mas ouve**, e que recua diante da luz.

No meio da noite, um capítulo opcional, **"O que a Luana viu"**: o quarto trancado da Luana, no andar de cima da pousada, e a **trilha das araucárias**, onde ela desapareceu. O **Caio** passa a ser jogável e guia o grupo até o abrigo velho, marcando o caminho com o próprio cachecol.

| | |
|---|---|
| **Gênero** | Terror narrativo / sobrevivência com escolhas |
| **Visão** | 2D de cima (top-down), luz dinâmica |
| **Plataforma** | PC (Windows), teclado e mouse |
| **Finais** | Vários, conforme quem sobrevive, se o gerador foi ligado e as decisões tomadas |

## Capturas de tela

| | |
|---|---|
| ![Diálogo com retrato](docs/screenshots/03_dialogo.jpg) | ![Escolha que muda a história](docs/screenshots/04_escolha.jpg) |
| *Diálogos com retratos dos personagens* | *Escolhas com consequências (efeito borboleta)* |
| ![Fogueira](docs/screenshots/05_fogueira.jpg) | ![Lanterna na pousada](docs/screenshots/06_pousada_lanterna.jpg) |
| *O grupo na fogueira, com o objetivo e a bateria da lanterna* | *A lanterna da Lena, com luz e sombras em tempo real* |
| ![Perigo](docs/screenshots/09_perigo.jpg) | ![A luz afasta a criatura](docs/screenshots/10_luz_afasta.jpg) |
| *O Eco se aproxima: as bordas da tela ficam vermelhas* | *A luz da lanterna faz a criatura recuar* |
| ![Quarto do Seu Valdir](docs/screenshots/08_quarto_valdir.jpg) | ![Gerador ligado](docs/screenshots/11_gerador_ligado.jpg) |
| *Interiores: o quarto do zelador, no apagão* | *Casa do gerador depois do conserto* |
| ![Como jogar](docs/screenshots/02_como_jogar.jpg) | ![Final](docs/screenshots/12_final.jpg) |
| *Tela "Como jogar" (menu inicial e pausa)* | *Tela final: quem sobreviveu e o que as escolhas causaram* |
| ![Quarto da Luana](docs/screenshots/13_quarto_luana.jpg) | ![Trilha das araucárias](docs/screenshots/14_trilha_cachecol.jpg) |
| *Capítulo "O que a Luana viu": o quarto trancado, o diário e o mural* | *A trilha das araucárias: o Caio marca o caminho certo com o cachecol* |
| ![Abrigo velho](docs/screenshots/15_abrigo_velho.jpg) | |
| *O abrigo velho, no fim da trilha: o pingente da Luana* | |

## Como clonar, abrir e rodar

### Requisitos

- [Unity Hub](https://unity.com/download) com o editor **Unity 6 (6000.5.7f1)**. Outra versão do Unity 6 também abre, mas pode pedir para atualizar o projeto.
- [Git](https://git-scm.com/downloads).
- Windows 10/11 ou macOS. Placa de vídeo com suporte a DirectX 11 / Metal.

### Passo a passo

1. **Clone o repositório:**
   ```bash
   git clone https://github.com/Bryan01santos/eco-da-noite.git
   ```
2. **Adicione o projeto no Unity Hub:** *Projects → Add → Add project from disk* e escolha a pasta `eco-da-noite`.
3. **Abra com o Unity 6000.5.7f1.** A primeira abertura demora alguns minutos: o Unity importa a arte e os sons e cria a pasta `Library` (que não vai para o Git).
4. **Abra a cena** `Assets/Scenes/MainMenu.unity` e aperte **Play (▶)**.

> Se alguma cena estiver faltando ou quebrada, use o menu **Eco da Noite → 1. Montar o jogo**. Ele recria as cenas `MainMenu`, `Game` e `Ending` a partir do código (personagens, história e mapas não são apagados).

## Como gerar o executável (build)

1. Menu **Eco da Noite → 7. Gerar versão para Windows (zip para o itch.io)**. Ele usa as cenas do *Build Settings*, na ordem `MainMenu`, `Game`, `Ending` (o "1. Montar o jogo" já deixa assim).
2. O jogo fica em `Builds/EcoDaNoite_Windows/EcoDaNoite.exe`, e o pacote para publicar é o **`EcoDaNoite_Windows.zip`**, na pasta do projeto. Nenhum dos dois vai para o Git.
3. Para testar o executável sem o Unity: **Eco da Noite → 8. Jogar a versão para Windows**. No executável não existem os atalhos de teste (F3 a F11).

### Publicar no itch.io

1. Em [itch.io](https://itch.io), entre na conta e vá em **Upload new project**.
2. **Kind of project:** *Downloadable*. **Classification:** *Games*.
3. Em **Uploads**, envie o `EcoDaNoite_Windows.zip` e marque a plataforma **Windows**.
4. Preencha título, descrição e capa (as capturas de `docs/screenshots` servem), escolha **Visibility: Public** e salve.

Quem baixar só precisa descompactar o zip e abrir o `EcoDaNoite.exe`.

Página publicada: **https://bryan01santos.itch.io/eco-da-noite** (gratuita, sem pagamento).

## Controles

| Tecla | Ação |
|---|---|
| **W A S D** ou setas | Andar |
| **SHIFT** | Correr (mais rápido, mas faz barulho: a criatura ouve) |
| **Mouse** | Mirar a lanterna ou a câmera |
| **F** | Lanterna (Lena) ou flash da câmera (Rafa) |
| **E** | Interagir: examinar, pegar itens, abrir portas, falar |
| **TAB** | Trocar de personagem (depois que o grupo se divide; o Caio entra quando aceita guiar a Lena) |
| **ESPAÇO**, **ENTER** ou clique | Avançar o diálogo; nas ações rápidas, apertar várias vezes |
| **ESC** | Pausar (Continuar, Como jogar, Menu principal, Sair) |

## Mecânicas

- **A criatura ouve, mas não enxerga.** Andar faz pouco barulho; correr faz muito. Perto demais, ela persegue. Bordas vermelhas na tela avisam que ela está perto.
- **Luz como defesa.** A lanterna faz o Eco recuar, mas a bateria acaba (pilhas recarregam). O flash da câmera do Rafa cega a criatura por mais tempo, mas o filme é limitado.
- **Segunda chance.** Na primeira vez que o Eco alcança a Lena, uma ação rápida permite se soltar; ela escapa ferida (anda mais devagar). Na segunda vez, é o fim.
- **A mochila fica na neve.** Quando a criatura leva a Bia ou o Rafa, a mochila dele cai no lugar em que ele foi pego, com um brilho fraco, e guarda tudo o que ele carregava (menos os itens pessoais). Dá para voltar e buscar as peças do gerador, mas a criatura costuma rondar por ali.
- **Diálogos e decisões** com escolhas, escolhas com tempo, ações rápidas (QTE) e avisos de "efeito borboleta" quando uma escolha terá consequências.
- **Quatro personagens jogáveis** (Lena, Bia, Rafa e, no capítulo opcional, Caio), cada um com a sua habilidade e o seu inventário. Itens podem ser entregues entre amigos.
- **Conserto do gerador em etapas:** conversar com o Seu Valdir, achar a chave do depósito, o fusível, a vela de ignição na caminhonete e a chave de vela no armário trancado; seguir o procedimento certo (ou levar um choque).
- **Áreas internas e externas** ligadas por portas: a pousada, a casa do gerador e a mata em volta. O Eco não entra em casa.
- **Finais compostos:** o título e as frases da tela final dependem do gerador, de quem sobreviveu e das decisões (a voz, o rádio, a confissão do Caio, o remédio do Seu Valdir...).
- **Capítulo opcional "O que a Luana viu":** só a Lena abre o quarto da Luana (andar de cima da pousada). O diário e o mural revelam o abrigo velho e o caminho na trilha das araucárias. A Lena pode pedir para o **Caio** guiar: ele entra na troca (TAB) e marca as três bifurcações com tiras do cachecol. Quem erra o caminho anda em círculos na neblina e chama a criatura, que segue o grupo de uma área ao ar livre para a outra. No abrigo, cada um vive uma coisa: a Lena encontra o pingente da Luana (e ouve a criatura dizer que não é a irmã), o Rafa fotografa o que ninguém deveria ver, o Caio volta ao lugar onde a deixou. Tudo isso muda as frases do final e abre uma nova opção no ataque final.

## Estrutura do projeto

```
eco-da-noite/
├── Assets/
│   ├── Art/              arte: personagens, retratos, ilustrações, interiores, itens, interface
│   ├── Data/             dados do jogo (ScriptableObjects e textos)
│   │   ├── Characters/   fichas dos personagens
│   │   ├── Itens/        itens (fusível, vela, chave...)
│   │   ├── Mapas/        mapas em texto (exterior, pousada e andar de cima, casa do gerador, trilha)
│   │   └── Story/        nós de diálogo da história
│   ├── Fonts/            fontes (IM Fell English, Spectral, Press Start 2P)
│   ├── Resources/Audio/  sons e músicas
│   ├── Scenes/           MainMenu, Game e Ending
│   └── Scripts/          código C# (comentado em português)
│       ├── Core/         GameManager (troca de cena, estado da partida), AudioManager
│       ├── Dialogue/     DialogueManager (diálogo, escolhas, cronômetro, ação rápida)
│       ├── Story/        DialogueNode, CharacterData, ItemData, Condicao, Consequencia
│       ├── Personagens/  movimento, troca de personagem, lanterna, câmera, inventário
│       ├── Gameplay/     o Eco, o diretor da cena, interações, efeitos
│       ├── Mundo/        áreas, portas, interações por etapa
│       ├── UI/           menu, pausa, HUD, inventário, vinheta de perigo, tela final
│       └── Editor/       montador automático das cenas (menu "Eco da Noite")
├── Packages/             lista de pacotes do Unity
├── ProjectSettings/      configurações do projeto
└── docs/                 documentação, guia do projeto e capturas de tela
```

Mais detalhes de cada sistema estão em [`docs/COMO_USAR.md`](docs/COMO_USAR.md).

## Arquitetura

```mermaid
flowchart LR
    GM["GameManager<br/>(estado da partida, troca de cena)"] --> MENU["MainMenu"]
    GM --> GAME["Game"]
    GM --> END["Ending<br/>(EndingScreen)"]
    GAME --> GD["GameDirector<br/>(liga história e mapa)"]
    GD --> DM["DialogueManager<br/>(diálogo, escolhas, QTE)"]
    DM --> NODES["DialogueNode<br/>(ScriptableObjects)"]
    NODES --> CC["Condições e<br/>Consequências"]
    CC --> GS["GameState<br/>(flags, itens, feridos, mortos)"]
    GD --> ECO["InimigoEco<br/>(ouve, persegue, recua da luz)"]
    GAME --> P["Personagem + ControlePersonagem<br/>+ Lanterna / Câmera / Inventário"]
    P --> INT["Interações (tecla E)<br/>portas, itens, NPCs"]
    INT --> DM
```

- **Dados separados do código:** a história é feita de `DialogueNode` (ScriptableObjects) com listas de **condições** (ter um item, uma flag, estar ferido...) e **consequências** (dar item, ferir, mudar objetivo, disparar evento). O efeito borboleta vem dessas listas.
- **Estado único da partida:** o `GameState` vive no `GameManager` (singleton com `DontDestroyOnLoad`) e passa da cena do jogo para a tela final.
- **Montador automático:** o menu **Eco da Noite → 1. Montar o jogo** monta as três cenas por código (mapas em texto, luzes, personagens, HUD, história). Assim a cena nunca fica inconsistente com os dados.

## Tecnologias

- **Unity 6** (6000.5.7f1) com **URP 2D**: Light 2D, sombras 2D, normal maps e pós-processamento.
- **C#** (60 scripts, cerca de 9.300 linhas, comentados em português).
- **Input System** (teclado e mouse) e **uGUI** para a interface.
- **Tilemap 2D** e mapas descritos em arquivos de texto.
- **ScriptableObjects** para personagens, itens e nós de diálogo.
- **Unity Version Control** para o versionamento durante o desenvolvimento e **Git/GitHub** para a entrega.

## Ferramentas de teste

Atalhos que **só funcionam no Play dentro do Unity** (nunca no jogo exportado):

| Tecla | Efeito |
|---|---|
| F3 / F4 | Leva o personagem à porta do quarto da Luana / ao começo da trilha das araucárias |
| F5 / F6 / F7 | Leva o personagem ao quarto do Seu Valdir / casa do gerador / caminhonete |
| F8 | Enche a bateria da lanterna (Lena) ou o filme da câmera (Rafa) |
| F9 | Dá todos os itens do conserto do gerador |
| F10 | Faz a criatura aparecer à frente do personagem |
| F11 | Salva uma captura da tela em `Screenshots/` |

O menu **Eco da Noite** também tem **5. Exportar projeto** (gera um `.zip` com `Assets`, `Packages` e `ProjectSettings`) e **6. Capturar tela do jogo**.

## Histórico de versões

O desenvolvimento foi versionado no **Unity Version Control** (Plastic SCM). Principais versões (*changesets*):

| Versão | Data | O que mudou |
|---|---|---|
| 1 | 29/09/2026 | Projeto criado (configurações iniciais) |
| 2 | 25/11/2026 | Primeira versão completa da pasta `Assets`: áreas internas e portas |
| 3 | 25/11/2026 | Itens, inventário e o conserto do gerador com o Seu Valdir |
| 4 | 26/11/2026 | Lena, Bia e Rafa jogáveis, com habilidades e troca por TAB |
| 5 | 29/11/2026 | Finais compostos e o ramo "noite no escuro" |
| 6 e 7 | 30/11/2026 | Bateria da lanterna mais longa, interiores em alta definição, guia do projeto |
| 8 e 9 | 30/11/2026 | Correção da caminhonete, amigos que conversam, decisões do rádio e da confissão do Caio |
| 10 | 05/12/2026 | Polimento para a entrega: segunda chance, vinheta de perigo, menu de pausa e tela "Como jogar", correções na interface e na tela final |
| 11 | 05/12/2026 | Ferramentas para a entrega: captura de tela (F11) e exportação do projeto para o GitHub |
| 12 | 05/12/2026 | Capítulo "O que a Luana viu": andar de cima da pousada e quarto da Luana, trilha das araucárias com bifurcações e o abrigo velho, Caio jogável, a criatura que segue entre áreas e novas frases no final |
| 15 | 06/12/2026 | Arte nova: a cama do Seu Valdir, a ilustração da caminhonete atolada na neve (fundo das falas da caminhonete) e os ícones da vela, da chave de vela e do fusível |
| 16 | 06/12/2026 | Ninguém atravessa mais os objetos: a ordem de desenho segue a frente da base (pousada, casa do gerador) e os troncos da fogueira, a placa e os marcos da trilha ganharam colisão. Caminhonete nova no mapa (arte de 3/4 em fatias, colisão no contorno da base) e a versão para Windows para o itch.io (menus 7 e 8) |
| 18 | 07/12/2026 | A mochila de quem a criatura leva (Bia ou Rafa) cai na neve com tudo o que ele carregava: dá para voltar e buscar as peças do gerador. Versão para Windows gerada de novo |

A partir da entrega, o repositório no GitHub recebe as próximas versões.

## Créditos

- **Desenvolvimento, roteiro e design:** Bryan Abner Santos e Guilherme Benjamim Sordi.
- **Fontes:** IM Fell English, Spectral e Press Start 2P (Google Fonts, licença SIL Open Font License).
- **Motor:** Unity 6.

Projeto acadêmico, sem fins comerciais.
