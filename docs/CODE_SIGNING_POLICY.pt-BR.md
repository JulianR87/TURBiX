# Política de assinatura de código

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## O que é assinado

`TURBiX.exe` (portable) e `TURBiX-Setup.exe` (instalador), os dois arquivos publicados nas [Releases](../../../releases) deste repositório. Nada mais é assinado.

Os dois são compilados a partir do código-fonte deste repositório por um fluxo do GitHub Actions ([`release.yml`](../.github/workflows/release.yml)) e só são assinados a partir dessa compilação. O instalador leva dentro o `TURBiX.exe` já assinado.

## Papéis

- **Autores e revisores:** o mantenedor, [JulianR87](https://github.com/JulianR87), e quem colabora com pull requests que o mantenedor revisa e incorpora.
- **Quem aprova as solicitações de assinatura:** [JulianR87](https://github.com/JulianR87).
- O mantenedor usa autenticação de vários fatores no GitHub e no SignPath.

## Política de privacidade

O TURBiX não transfere informações para outros sistemas em rede, a menos que a pessoa que o usa ou o instala peça expressamente.

De fábrica, não usa a Internet para nada. A única exceção é opcional e vem desativada (Ajustes › Atualizações): se a pessoa a ativar, ou apertar «Procurar agora», o TURBiX pergunta ao GitHub qual é a última versão e a lista de novidades no idioma dela. Não envia nada do PC e nunca baixa nem instala nada sozinho. (Há outros dois casos, avisados na tela: o reparo `DISM /RestoreHealth` e a ativação de alguns recursos do Windows podem fazer o *próprio Windows* baixar arquivos do Windows Update.)

## Como avisar de um problema

Problemas de segurança: veja [SECURITY](SECURITY.pt-BR.md). Qualquer coisa estranha em uma compilação assinada: abra uma [issue](../../../issues).
