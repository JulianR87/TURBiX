<p align="center">
  <img src="assets/brand/turbix-banner.pt-BR.png" alt="TURBiX: Windows sem espiões e sem lixo" width="100%">
</p>

<p align="center">
  <a href="README.md">English</a> ·
  <a href="README.es.md">Español</a> ·
  <b>Português (Brasil)</b> ·
  <a href="README.fr.md">Français</a> ·
  <a href="README.de.md">Deutsch</a> ·
  <a href="README.ru.md">Русский</a>
</p>

<p align="center"><sub>Livre e de código aberto · <a href="#colaborar">Colaborar</a> · <a href="#doações">Doar</a></sub></p>

# TURBiX

<p align="center">
  <a href="https://github.com/JulianR87/TURBiX/releases/latest"><img src="https://img.shields.io/github/v/release/JulianR87/TURBiX?color=C8F031&labelColor=12140F" alt="release"></a>
  <a href="https://github.com/JulianR87/TURBiX/releases"><img src="https://img.shields.io/github/downloads/JulianR87/TURBiX/total?color=C8F031&labelColor=12140F" alt="downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/JulianR87/TURBiX?color=C8F031&labelColor=12140F" alt="license"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-C8F031?labelColor=12140F" alt="Windows 10 | 11">
</p>

<p align="center"><b><a href="https://github.com/JulianR87/TURBiX/releases/latest">Baixar a versão mais recente</a></b></p>

O TURBiX é um programa gratuito e de código aberto para **Windows 10 e Windows 11** que faz quatro coisas:

- **Desativa a telemetria** e a coleta de dados do Windows e dos programas mais comuns.
- **Melhora o desempenho**: controla o que inicia com o Windows, libera memória RAM e deixa o PC pronto para jogar.
- **Diagnostica e repara**: descobre por que o computador está lento e aplica os reparos de praxe do Windows.
- **Limpa arquivos temporários, caches e restos** que ocupam espaço à toa.

É um único `TURBiX.exe`. Dá para usar sem instalar (também há um instalador para quem preferir) e não é preciso baixar mais nada: ele usa o .NET Framework 4.6.2, que já vem no Windows 10 (1607 ou posterior) e no Windows 11. Funciona em computadores de 32 e 64 bits e, a menos que você ative o aviso opcional de novas versões, não usa a Internet.

<p align="center">
  <img src="assets/screenshots/privacy.pt-BR.png" alt="TURBiX: Privacidade" width="49%">
  <img src="assets/screenshots/cleanup.pt-BR.png" alt="TURBiX: Limpeza" width="49%">
</p>
<p align="center">
  <img src="assets/screenshots/performance.pt-BR.png" alt="TURBiX: Desempenho" width="49%">
  <img src="assets/screenshots/fixes.pt-BR.png" alt="TURBiX: Soluções" width="49%">
</p>
<p align="center">
  <img src="assets/screenshots/benchmark.pt-BR.png" alt="TURBiX: Benchmark" width="49%">
  <img src="assets/screenshots/windows-index.pt-BR.png" alt="TURBiX: Índice do Windows" width="49%">
</p>
<p align="center">
  <img src="assets/screenshots/windows-features.pt-BR.png" alt="TURBiX: Recursos do Windows" width="49%">
</p>

## Sumário

- [Em resumo](#em-resumo)
- [O que ele faz](#o-que-ele-faz)
- [Ajustes, ícone ao lado do relógio e segundo plano](#ajustes-ícone-ao-lado-do-relógio-e-segundo-plano)
- [Restaurar, registro de atividades e novidades](#restaurar-registro-de-atividades-e-novidades)
- [Segurança](#segurança)
- [Requisitos](#requisitos)
- [Download e uso](#download-e-uso)
- [Idiomas](#idiomas)
- [Onde ele guarda os dados](#onde-ele-guarda-os-dados)
- [Opções de linha de comando](#opções-de-linha-de-comando)
- [Perguntas frequentes](#perguntas-frequentes)
- [Limitações conhecidas](#limitações-conhecidas)
- [Compilar](#compilar)
- [Marca](#marca)
- [Colaborar](#colaborar)
- [Licença](#licença)

## Em resumo

- **Tudo pode ser desfeito.** Antes de mudar qualquer coisa, o TURBiX guarda como estava. A seção **Restaurar** devolve cada sessão de mudanças ao estado anterior.
- **Cada opção é explicada.** Todas têm um botão **?** que conta em poucas linhas o que ela faz e qual é o efeito.
- **Primeiro olha, depois mexe.** A limpeza, o diagnóstico, a saúde e o Registro são analisados sem alterar nada, você decide o que aplicar.
- **Honesto.** Não promete milagre: se o problema é um disco velho ou pouca memória, ele avisa. Também não traz “truques” que quebram coisas.
- **Não usa a Internet**, a menos que você peça. A única exceção é um aviso opcional de novas versões, desativado por padrão. Não envia dados, não tem contas nem propaganda.
- **Não mexe na segurança.** O Windows Update, o Microsoft Defender, o SmartScreen e o firewall ficam como estão.
- **Testado em máquinas virtuais limpas.** Cada versão é testada em um Windows 10 e 11 recém-instalados, com pouco hardware de propósito (Windows 10 com 2 núcleos e 2 GB de RAM, Windows 11 com 2 núcleos e 4 GB, o mínimo dele) para ficar parecido com um computador modesto. Com a otimização completa aplicada, no Windows 10 a memória em repouso caiu 31 % (de 1000 para 694 MB), os processos 28 % (de 88 para 63) e os serviços 18 % (de 97 para 80), com 1,1 GB de disco liberado. No Windows 11 a memória caiu 22 % (de 2019 para 1580 MB), os processos 14 % (de 129 para 112) e os serviços 7 % (de 88 para 82), com 3,1 GB liberados. A inicialização quase não mudou em nenhum dos dois. Os números são aproximados e vêm de um ambiente virtual, então podem ser melhores ou piores conforme o seu hardware. Em um PC físico costumam ser melhores, embora isso a gente não tenha medido.
- **Seis idiomas**, modo claro e escuro, e um ícone ao lado do relógio com atalhos.

## O que ele faz

### Privacidade e telemetria

| Grupo | O que cobre |
|---|---|
| Telemetria do Windows | Nível dos dados de diagnóstico, serviços DiagTrack e dmwappushservice, 10 tarefas agendadas de coleta, CEIP e inventário, relatório de erros, pedidos de comentários |
| Privacidade | ID de publicidade, histórico de atividades, experiências personalizadas, dados de escrita à tinta e digitação, lista de idiomas para sites, diagnóstico de aplicativos\*, rastreamento de aplicativos abertos\*, reconhecimento de fala online\*, localização\* |
| Anúncios e sugestões | Pesquisa na Web no menu Iniciar, aplicativos sugeridos, dicas e anúncios no Iniciar, na tela de bloqueio e no Explorador |
| Inteligência artificial | Copilot e Recall\* |
| Aplicativos | Telemetria do Office, da NVIDIA (se estiver instalada), de ferramentas de desenvolvimento (.NET, PowerShell, VS Code…), do Microsoft Edge\* e Otimização de Entrega com computadores da Internet\* |

\* Ajustes **avançados**: só são marcados com o perfil “Máximo”, porque podem desativar algum recurso. O aviso deles aparece em amarelo.

### Limpeza

Temporários do usuário e do Windows · downloads do Windows Update · cache da Otimização de Entrega · relatórios de erros · despejos de memória · arquivos de log do sistema · cache de Internet · cache dos navegadores (Chrome, Edge, Brave, Vivaldi, Opera, Firefox) · cache de aplicativos (Discord, Teams, Spotify, Steam, Slack, VS Code) · cache da Microsoft Store · cache DNS.

Opcionais: cache de shaders · miniaturas · instaladores de drivers · Lixeira · itens recentes · Prefetch · logs de eventos · limpeza do WinSxS com o DISM · instalação anterior do Windows (Windows.old e restos de atualizações, com a Limpeza de Disco do Windows).

Primeiro ele **analisa** (somente leitura) e mostra quanto cada categoria ocupa, depois você decide o que limpar.

**Espaço em disco.** Uma aba separada mede quanto cada pasta de um disco ocupa, para ver para onde foi o espaço. Você entra nas pastas com um clique e pode abri-las no Explorador de Arquivos. Só lê: dali nada é apagado nem movido.

### Desempenho

- **Inicialização do Windows.** Lista os programas que abrem sozinhos quando você entra no Windows (Registro, pasta Inicializar e aplicativos da Microsoft Store) e permite ativar ou desativar cada um com um botão. Usa o mesmo mecanismo do Gerenciador de Tarefas: não desinstala nada.
- **Serviços de outros programas.** Os serviços que não são da Microsoft e iniciam com o Windows (atualizadores, auxiliares, inicializadores). Ao desativar um, ele passa para “Manual”, com cópia e reversão. Os de segurança, os de drivers e os que outro serviço precisa ficam bloqueados. Em manual, um serviço nem sempre inicia quando é necessário, e o TURBiX avisa.
- **Processos.** Todos os processos abertos, como no Gerenciador de Tarefas, com processador, memória, disco e threads. Os processos que cada programa abre aparecem embaixo dele, cada “Host de Serviço” diz qual serviço executa e dá para finalizar uma tarefa (os processos de que o Windows precisa ficam bloqueados).
- **Memória RAM.** Uso em tempo real, programas que mais ocupam, botão para liberar memória (reduz os conjuntos de trabalho e esvazia a lista em espera) e liberação automática a cada 5, 10, 15, 30 ou 60 minutos enquanto o TURBiX estiver aberto, mesmo que só ao lado do relógio. Ele avisa com uma notificação do Windows quanta memória liberou. Liberar memória ajuda quando ela está quase cheia, não acelera um computador que tem memória de sobra.
- **Jogos.** 13 ajustes: Modo de Jogo, gravação em segundo plano (Game DVR), avisos da Xbox Game Bar, atalhos de acessibilidade, aceleração do mouse\*, prioridade multimídia, agendamento de GPU acelerado por hardware\*, plano “Alto desempenho”\*, limitação de energia\*, Edge em segundo plano, apps da Store em segundo plano\*, widgets\* e efeitos visuais\*.
- **Modo turbo.** Usa o plano de energia “Alto desempenho” só enquanto você joga ou faz algo pesado e volta ao plano anterior ao desativar ou fechar o TURBiX. Pode ser ativado sozinho ao detectar um jogo em tela cheia (nunca na bateria) e também está no Início e no ícone ao lado do relógio.

Ficam de fora, de propósito, os “truques” que quebram coisas ou não servem para nada: desligar os serviços do Xbox, o SysMain ou o arquivo de paginação, mudanças com `bcdedit` e qualquer coisa que enfraqueça a segurança.

### Benchmark

Testes próprios, sem programas externos nem Internet, para comparar o computador com ele mesmo antes e depois de otimizar: processador (um núcleo e todos), memória RAM (cópia e tempo de acesso), disco (leitura e gravação sequenciais e aleatórias de 4 KB), placa de vídeo (Direct3D 11, fora da tela) e sistema (memória em uso, processos, threads, serviços, tempo para abrir um programa e arquivos pequenos). Você salva uma medição como **referência** e a seguinte mostra a diferença de cada valor. Diferenças pequenas aparecem como “Igual”, porque duas execuções nunca dão exatamente o mesmo resultado. Os pontos não são comparáveis com os de outros programas.

### Índice do Windows

A avaliação que o Windows 7 mostrava (“Índice de Experiência do Windows”): uma nota de 1,0 a 9,9 para o processador, a memória, os elementos gráficos e o disco, e uma pontuação básica que é a mais baixa de todas. As notas são calculadas pelo WinSAT, a ferramenta incluída no Windows. O TURBiX as lê, traduz cada uma em palavras e pode pedir uma nova avaliação. Cada componente também pode ser medido separadamente. O Windows não avalia mais os gráficos de jogos (sempre devolve 9,9), então essa nota vem do teste Direct3D 11 do TURBiX: usa uma escala própria, só como referência, e não conta na pontuação básica.

### Rede

- **Tráfego.** Quais programas usam a rede e quanto baixam e enviam, ao vivo e no total, agrupados por programa. Cada «Host de serviço» diz qual serviço do Windows é. Conta só tráfego de rede real (o que não sai do próprio computador é ignorado) e precisa de permissões de administrador.
- **Conexões.** Cada conexão TCP com seu programa, endereço e porta remotos, o serviço (HTTPS, DNS…), se vai para a Internet, a rede local ou este computador, e seu estado. Dá para fechar uma conexão com um clique (só IPv4). O programa pode abrir outra.
- **Portas abertas.** Quem está escutando, e se só se acessa a partir deste computador ou está aberta à rede. As portas sensíveis (compartilhar arquivos, área de trabalho remota, bancos de dados…) são marcadas para revisão.
- **Bloqueios.** Bloqueia um programa, um endereço IP ou uma porta com regras do Firewall do Windows, agrupadas em «TURBiX». Aparecem na aba Bloqueios e saem com «Desbloquear». O TURBiX não bloqueia componentes do Windows, a si mesmo, seu roteador nem seus servidores DNS, porque cortaria sua própria conexão. As regras continuam no Firewall mesmo se você desinstalar o TURBiX, então desbloqueie antes. Não usa a Internet: não resolve nomes de computadores.

### Aplicativos

- **Aplicativos do Windows.** Remove os aplicativos pré-instalados de uma lista conhecida (jogos e aplicativos de propaganda, Paciência, Clipchamp, Notícias, Cortana, Skype…) com o gerenciador de pacotes do Windows, sem PowerShell. Nunca oferece a Loja, o Xbox, a Calculadora, o “Obter Ajuda” nem componentes do sistema. Isso não é desfeito em “Restaurar”: os aplicativos são reinstalados pela Microsoft Store.
- **Programas instalados.** A lista de Configurações › Aplicativos, com tamanho e busca. “Desinstalar” abre o desinstalador oficial de cada programa. “Salvar lista” grava seus programas e aplicativos da Microsoft Store em um arquivo (tabela para Excel ou texto), útil antes de formatar.
- **Recursos do Windows.** Desativa componentes antigos ou de nicho (SMB 1.0, PowerShell 2.0, impressora e visualizador XPS, Gravador de Passos, Pastas de Trabalho e, como opcionais, Fax e Scanner, WordPad, o Media Player clássico…) e ativa os que alguns programas pedem (.NET Framework 3.5, DirectPlay, Área Restrita do Windows). Cada um é explicado e pode ser reativado. Para alguns, o *Windows* baixa os arquivos do Windows Update.

### Saúde

Estado de cada componente, de acordo com o que ele informa ao Windows: discos (S.M.A.R.T.: saúde, desgaste, temperatura, horas de uso, erros), bateria (capacidade em relação a uma nova e ciclos), memória RAM, processador (erros de hardware WHEA, temperatura se o computador a informar), placa de vídeo e idade do driver, dispositivos com problema de driver, e telas azuis, desligamentos inesperados e erros de disco dos últimos 30 dias. Somente leitura.


### Soluções

- **Diagnóstico** (na tela inicial). Verifica as causas mais comuns de um PC lento: disco mecânico ou com falhas, pouco espaço, pouca memória, programas demais na inicialização, dias sem reiniciar, reinicialização pendente e plano de energia. Só lê, cada ponto explica o que fazer.
- **Reparar.** Os reparos padrão do Windows em um clique: SFC, DISM RestoreHealth, verificação de disco (`chkdsk /scan`), redefinir a rede, destravar a fila de impressão e reiniciar o Windows Explorer.
- **Registro do Windows.** Procura entradas que apontam para arquivos que não existem mais (inicializações quebradas, programas fantasmas na lista de desinstalação, caminhos e bibliotecas de programas apagados, cache de nomes) e as remove, guardando antes uma cópia que pode ser restaurada. Só marca o que dá para comprovar, não mexe em classes COM nem em associações de arquivos.
- **Ajustes do Windows.** Extensões de arquivo visíveis, destaques da pesquisa, avisos da conta no menu Iniciar, “Finalizar tarefa” na barra de tarefas, menu de contexto clássico\*, Explorador em “Este Computador”\*, Sensor de Armazenamento, Inicialização Rápida\*, hibernação\* e SysMain em discos mecânicos\* (só é oferecido se o Windows estiver em um HD). Barra de tarefas e Iniciar: atalho do Edge depois de atualizar, botões Reunir agora, Chat e Cortana, Visão de Tarefas\*, pesquisa como ícone\*, barra à esquerda\*, arquivos recentes\* e arquivos ocultos\*. Serviços opcionais: Fax, modo de demonstração para lojas, mapas offline, compartilhamento do Windows Media Player, Windows Insider\*, Assistente de Compatibilidade de Programas\*, Spooler de Impressão\* e indexação de pesquisa\*.


## Ajustes, ícone ao lado do relógio e segundo plano

A página **Ajustes** reúne tudo o que dá para configurar no próprio TURBiX:

- **Aparência e idioma.** Tema claro, escuro ou igual ao do Windows. O idioma segue o do Windows, mas você pode escolher outro.
- **Abrir o TURBiX ao iniciar o Windows.** Ele fica ao lado do relógio, sem abrir a janela, para que a liberação automática de memória esteja sempre ativa. Como o TURBiX precisa de permissões de administrador, ele usa uma tarefa do Agendador de Tarefas chamada “TURBiX”, que é apagada quando você desativa a opção.
- **Ícone ao lado do relógio.** Fica na área de notificação, dois cliques abrem a janela. Com o botão direito: abrir o TURBiX, liberar memória RAM, limpar arquivos temporários, abrir os Ajustes ou sair. As ações do menu avisam o resultado com uma notificação do Windows.
- **Continuar funcionando ao fechar a janela.** O X esconde a janela e o TURBiX fica ao lado do relógio. Para fechá-lo de vez, use “Sair do TURBiX”, que pede confirmação (dá para desativar).
- **Liberação automática de memória.** De quanto em quanto tempo, só se o uso passar de 80 % e se ele avisa a cada vez.
- **Atualizações.** Um aviso opcional de novas versões, desativado por padrão, e um botão «Procurar agora».
- **Dados.** Abrir a pasta de dados e voltar todas as opções ao padrão.

Se o TURBiX já estiver aberto e você abri-lo de novo, aparece a janela que já existia em vez de uma segunda cópia. Com a janela escondida ele quase não usa o processador: só verifica a memória a cada 30 segundos.

## Restaurar, registro de atividades e novidades

- **Restaurar.** Sempre que você aplica ajustes ou repara o Registro, é criada uma sessão com a cópia do que havia. Daqui você reverte a sessão inteira com um clique. Também abre a “Restauração do Sistema” do Windows.
- **Registro de atividades.** Tudo o que o TURBiX faz fica anotado, com hora e resultado, em um arquivo por dia. Dá para copiar ou abrir a pasta.
- **Novidades.** As mudanças de cada versão, dentro do programa e no idioma da interface. É o mesmo conteúdo do [`src/Turbix/Changelog/pt.md`](src/Turbix/Changelog/pt.md).

## Segurança

- **Nunca** são desativados o Windows Update, o Microsoft Defender, o SmartScreen nem o firewall, e o arquivo `hosts` não é alterado.
- Antes de mudar um valor, o original é guardado em `C:\ProgramData\TURBiX\Backups`. Na seção **Restaurar** você pode reverter cada sessão com um clique.
- Opcionalmente, ele cria um **ponto de restauração** do Windows antes de aplicar.
- Navegadores: só o cache é apagado. Cookies, senhas, histórico e sessões abertas não são tocados.
- Se um programa estiver aberto, o cache dele é pulado. Os temporários com menos de 24 horas são mantidos, a não ser que você ative o modo agressivo.
- A limpeza nunca segue links simbólicos nem junções de pastas.
- Tudo fica anotado em `C:\ProgramData\TURBiX\Logs`.
- O TURBiX, de fábrica, não se conecta à Internet e nunca envia dado nenhum. A única exceção é o aviso opcional de novas versões (veja abaixo).

### Atualizações e Internet

O TURBiX não usa a Internet. Há uma exceção opcional e ela vem **desativada**: em **Ajustes › Atualizações** você pode ativar o aviso de novas versões.

- Com o aviso ativado, ao abrir o TURBiX faz duas consultas HTTPS ao GitHub: a última publicação deste repositório (o número da versão) e a lista de novidades no seu idioma.
- Não envia nada do seu PC: nem seu nome, nem suas configurações, nem a lista do que você tem instalado. O GitHub vê o seu endereço IP, como em qualquer visita.
- Se houver uma versão mais nova, um aviso mostra o que ela traz e um botão abre a página do download. O TURBiX nunca baixa nem instala nada sozinho: atualizar fica por sua conta.
- Avisa uma vez por versão. O botão «Procurar agora» consulta uma vez, quando você o aperta, mesmo com o aviso desativado.
- Com o ajuste desativado, o TURBiX não se conecta a nada. A barra lateral diz isso («Não usa a Internet») e muda para «Internet só para buscar versões» quando você ativa.

### Assinatura de código

O TURBiX solicitou à [SignPath Foundation](https://signpath.org) a assinatura gratuita de código ([SignPath.io](https://signpath.io)). Até a aprovação, `TURBiX.exe` e `TURBiX-Setup.exe` não são assinados, por isso o Windows SmartScreen avisa na primeira vez. Depois de aprovada, as versões serão compiladas no GitHub Actions e assinadas com um certificado emitido pela SignPath Foundation. Os detalhes estão na [política de assinatura de código](docs/CODE_SIGNING_POLICY.pt-BR.md).

## Requisitos

- Windows 10 versão 1607 ou posterior, ou Windows 11. 32 ou 64 bits.
- .NET Framework 4.6.2 ou posterior, que já vem com essas versões do Windows. Não é preciso instalar nada.
- Uma conta com permissões de administrador.
- Não precisa de conexão com a Internet. Só o aviso opcional de novas versões (desativado por padrão) faz o TURBiX se conectar. Em dois casos, ambos avisados, é o *Windows* que pode baixar arquivos do Windows Update: o reparo `DISM /RestoreHealth` e a ativação de alguns recursos do Windows.

## Download e uso

Há duas formas de usar, as duas na seção [Releases](../../releases):

- **Instalador (`TURBiX-Setup.exe`).** Copia o TURBiX para `Arquivos de Programas`, cria o atalho no menu Iniciar (e na área de trabalho, se você quiser) e o adiciona à lista de aplicativos do Windows, por onde ele é desinstalado como qualquer outro programa.
- **Portable (`TURBiX.exe`).** A versão que não precisa de instalação: um único arquivo que você executa de qualquer pasta ou de um pendrive.

Nos dois casos, o Windows vai pedir permissões de administrador, porque elas são necessárias para mudar as configurações do sistema. Depois, comece pela **Otimização rápida** ou veja cada seção.

Desinstalar o TURBiX não desfaz as mudanças que ele aplicou no Windows: se quiser voltar atrás, use antes a seção **Restaurar**. As cópias de segurança ficam em `C:\ProgramData\TURBiX`.

> **Aviso do SmartScreen.** Enquanto o executável não tiver assinatura digital, o Windows pode mostrar “O Windows protegeu o computador”. Clique em *Mais informações → Executar assim mesmo*. Se preferir, compile você mesmo a partir do código.

> **Antivírus.** Algum antivírus pode marcar o TURBiX por engano com uma detecção genérica: é um programa novo, sem assinatura, que pede permissões de administrador e muda as configurações do Windows. O TURBiX não se conecta à Internet por padrão (a única exceção é o aviso opcional de novas versões) e todo o código dele está neste repositório. Se acontecer com você, dá para verificar o arquivo no VirusTotal, compilar você mesmo ou avisar em [Issues](../../issues) para reportarmos ao fabricante.

> **Vários usuários.** Os ajustes por usuário (por exemplo, o ID de publicidade) são aplicados à conta que executa o TURBiX. Em um computador com várias contas, execute-o em cada uma.

## Idiomas

O TURBiX aparece sozinho no idioma do Windows: **espanhol, inglês, português (Brasil), francês, alemão e russo**. Com qualquer outro idioma, ele aparece em inglês. Em **Ajustes** dá para escolher outro, a mudança aparece quando você abre o TURBiX de novo.

Os textos ficam em arquivos de texto simples (`src/Turbix/Strings/<área>.<idioma>.txt`), um por idioma. O guia para corrigir ou adicionar uma tradução está em [`tools/TRANSLATING.pt-BR.md`](tools/TRANSLATING.pt-BR.md).

## Onde ele guarda os dados

| O quê | Onde |
| --- | --- |
| Cópias de segurança de cada mudança | `C:\ProgramData\TURBiX\Backups` |
| Registro de atividades (um arquivo por dia) | `C:\ProgramData\TURBiX\Logs` |
| Preferências (tema, idioma, opções dos Ajustes) | Registro: `HKEY_CURRENT_USER\Software\TURBiX` |
| Inicialização com o Windows | Tarefa “TURBiX” do Agendador de Tarefas |
| Programa instalado (só com o instalador) | `C:\Program Files\TURBiX` |

A pasta em `ProgramData` só pode ser alterada por administradores. O TURBiX não guarda mais nada e não grava fora desses lugares, além das mudanças que você decide aplicar.

## Opções de linha de comando

| Opção | O que faz |
| --- | --- |
| `--lang es\|en\|pt\|fr\|de\|ru` | Abre o TURBiX nesse idioma, sem mudar a preferência salva. |
| `--startup` | Inicia ao lado do relógio, sem mostrar a janela. É o que a tarefa de inicialização usa. |
| `--uninstall` | Desinstala a cópia instalada. É o que o Windows chama em Configurações › Aplicativos. |
| `TURBiX-Setup.exe --silent` | Instala sem mostrar nenhuma janela (para gerenciadores de pacotes e instalações automáticas). Com `--no-desktop`, não cria o atalho na área de trabalho. |
| `--uninstall --silent` | Desinstala sem perguntar. |

## Perguntas frequentes

**O TURBiX vai fazer meu PC voar?**
Depende do que está deixando ele lento. Tirar programas da inicialização, liberar espaço e desligar serviços que você não usa faz diferença. Se o problema for um disco mecânico ou pouca memória, o TURBiX avisa, mas isso só se resolve trocando a peça.

**Posso desfazer o que fiz?**
Sim, em **Restaurar**, a sessão inteira de cada vez. Duas coisas não são revertidas por lá: os arquivos apagados na Limpeza e os aplicativos do Windows removidos, que são reinstalados pela Microsoft Store. A interface avisa antes de você confirmar.

**É seguro limpar o Registro?**
O TURBiX só remove entradas que apontam para arquivos que ele comprovou que não existem mais, e guarda uma cópia antes. Ele não “otimiza” nem compacta o Registro, e diz isso com todas as letras: limpar o Registro não acelera o computador.

**Por que ele pede permissões de administrador?**
Porque quase tudo o que ele faz (serviços, tarefas agendadas, configurações do sistema, limpeza de pastas do Windows) exige isso.

**Preciso deixá-lo aberto?**
Não. Os ajustes continuam aplicados mesmo que você feche o TURBiX. Ele só precisa ficar aberto ao lado do relógio se você quiser a liberação automática de memória.

**Ele envia algum dado?**
Nenhum. Nem estatísticas, nem contas, nem telemetria. A única função de rede é um aviso opcional de novas versões, desativado por padrão, que pergunta ao GitHub qual é a última versão e não envia nada do seu PC.

**Como eu atualizo?**
Baixe a versão nova. Se você ativar o aviso de versões em Ajustes, o TURBiX avisa quando houver uma e o que ela traz. Com o instalador, instale por cima: ele mantém os ajustes e as cópias de segurança. Com a versão portable, substitua o arquivo.

## Limitações conhecidas

- Uma tarefa longa não pode ser cancelada no meio, enquanto trabalha, o TURBiX não deixa que você o feche.
- A reversão é da sessão inteira, não de um ajuste isolado.
- Se o TURBiX for aberto com uma conta de administrador diferente da sua, os ajustes por usuário são aplicados a essa conta. O diagnóstico avisa.
- A aba “Inicialização” não lista as tarefas agendadas que rodam quando você entra no Windows.
- Os registros de atividades e as cópias antigas não são apagados sozinhos.

## Compilar

Você precisa do [SDK do .NET](https://dotnet.microsoft.com/download) (6 ou posterior). Os assemblies de referência do .NET Framework são baixados automaticamente.

```cmd
build.cmd
```

Ficam dois arquivos em `dist`: `TURBiX.exe` (portable) e `TURBiX-Setup.exe` (instalador, que leva dentro o mesmo `TURBiX.exe`). Para compilar só o programa, você também pode usar `dotnet build src\Turbix -c Release`.

O programa é C# com WPF sobre o .NET Framework 4.6.2, sem pacotes externos e sem PowerShell: um único exe sem dependências.

### Estrutura

```
src/Turbix/
  Core/          Registro, serviços, tarefas, cópias, memória, processos, saúde, instalador
  Tweaks/        Catálogos de ajustes (privacidade, jogos e Windows) e motor que os aplica e reverte
  Cleanup/       Catálogo de limpeza e motor de análise e exclusão
  ViewModels/    Lógica da interface (MVVM)
  Views/         Páginas WPF, diálogos, ícone ao lado do relógio e janela do instalador
  Controls/      Botão de ajuda “?”, anel de progresso e conversores
  Themes/        Paletas clara e escura, tipografia, estilos e troca de tema
  Localization/  Carregamento de textos e plurais por idioma
  Strings/       Textos da interface, um arquivo por área e idioma
  Changelog/     “Novidades” traduzido (o espanhol é o CHANGELOG.md)
tools/           Verificador de textos e guia de tradução
assets/brand/    Logotipo e banner
```

Para adicionar um ajuste, edite `Tweaks/TweakCatalog.cs` (privacidade), `GamingCatalog.cs` ou `WindowsCatalog.cs`. Cada ajuste é uma lista de ações de Registro, serviço ou tarefa, e o motor cuida da cópia e da reversão. Para adicionar uma categoria de limpeza, edite `Cleanup/CleanupCatalog.cs`. Todo texto visível fica em `Strings`, nos seis idiomas, `python tools/check_strings.py` verifica se não falta nenhum.

## Marca

O logotipo é um “T” em estilo estêncil, inclinado, sobre um quadrado verde-limão (`#C8F031`) com tinta quase preta (`#12140F`). A fonte dos títulos é a Bahnschrift, que já vem no Windows. Os arquivos estão em [`assets/brand`](assets/brand).

## Colaborar

O TURBiX é um projeto público, gratuito e sem propaganda. Não coleta dados nem tem versão paga: é mantido no tempo livre e com a ajuda de quem usa. Toda colaboração conta, e não precisa saber programar:

- **Avise de um erro ou sugira uma melhoria** em [Issues](../../issues). Quanto mais detalhes (versão do Windows, o que você fez, o que esperava), mais fácil fica corrigir.
- **Melhore uma tradução.** Os textos ficam em `src/Turbix/Strings` e o guia em [`tools/TRANSLATING.pt-BR.md`](tools/TRANSLATING.pt-BR.md).
- **Envie código** com um *pull request*: um ajuste novo, uma categoria de limpeza ou uma correção.
- **Conte para alguém** que possa aproveitar. É a melhor forma de o projeto crescer.

### Doações

Se o TURBiX poupou seu tempo ou recuperou um computador que andava lento, você pode apoiar o desenvolvimento com uma doação. É totalmente voluntária: o programa é e vai continuar sendo gratuito, com ou sem ela.

| Moeda | Rede | Endereço |
| --- | --- | --- |
| **Bitcoin (BTC)** | Bitcoin | `bc1q527vjd3vcj6vwg6dg8g0dengh6hd9944l73jqe` |
| **Ethereum (ETH)** | BEP20 (BNB Smart Chain) | `0xC1162610b1A6b8532f4233Db598F624D8EF4d2C4` |
| **Tether (USDT)** | BEP20 (BNB Smart Chain) | `0xC1162610b1A6b8532f4233Db598F624D8EF4d2C4` |

> **Importante: confira a rede antes de enviar.** BTC só pela rede Bitcoin, ETH e USDT só pela rede BEP20. Um envio por outra rede se perde e não pode ser recuperado.

Obrigado por ajudar o TURBiX a continuar livre.

## Licença

[MIT](LICENSE). Microsoft, Windows, Edge, Office e Copilot são marcas da Microsoft Corporation. O TURBiX não é afiliado à Microsoft.
