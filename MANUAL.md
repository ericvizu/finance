# Manual do Finance

Ache o que você quer fazer e siga os passos. Escrito para a versão 1.4.5 (o número fica no rodapé do menu).

Nos exemplos, `nubank` é um cartão, `banco` é uma conta e `ana` é uma pessoa. Troque pelos nomes que você cadastrou.

## Quero…

**Lançar gastos**

- [Lançar um gasto](#lançar-um-gasto)
- [Lançar várias unidades da mesma coisa](#lançar-várias-unidades-da-mesma-coisa)
- [Separar uma compra em categorias](#separar-uma-compra-em-categorias)
- [Criar um botão para o que lanço sempre](#criar-um-botão-para-o-que-lanço-sempre)
- [Lançar pelo celular](#lançar-pelo-celular)

**Acertar contas com pessoas**

- [Registrar que alguém pagou algo por mim](#registrar-que-alguém-pagou-algo-por-mim)
- [Descontar uma parte do pix que devo](#descontar-uma-parte-do-pix-que-devo)
- [Dividir ou cobrar uma conta que eu paguei](#dividir-ou-cobrar-uma-conta-que-eu-paguei)
- [Mandar o pix do mês](#mandar-o-pix-do-mês)
- [Mostrar a conta para a pessoa](#mostrar-a-conta-para-a-pessoa)

**Cuidar do cartão**

- [Comprar parcelado](#comprar-parcelado)
- [Pagar a fatura](#pagar-a-fatura)
- [Fazer a fatura bater com a do banco](#fazer-a-fatura-bater-com-a-do-banco)
- [Registrar que a loja devolveu o dinheiro](#registrar-que-a-loja-devolveu-o-dinheiro)

**Registrar dinheiro que entra**

- [Lançar um dinheiro que recebi](#lançar-um-dinheiro-que-recebi)
- [Receber o salário todo mês](#receber-o-salário-todo-mês)

**Cuidar do que se repete e do que guardo**

- [Cadastrar uma conta que vem todo mês](#cadastrar-uma-conta-que-vem-todo-mês)
- [Passar dinheiro de uma conta para outra](#passar-dinheiro-de-uma-conta-para-outra)
- [Juntar dinheiro num cofrinho](#juntar-dinheiro-num-cofrinho)

**Consultar e corrigir**

- [Descobrir quanto gastei](#descobrir-quanto-gastei)
- [Corrigir ou apagar um lançamento](#corrigir-ou-apagar-um-lançamento)
- [Cadastrar conta, cartão ou categoria](#cadastrar-conta-cartão-ou-categoria)
- [Trazer lançamentos de uma planilha](#trazer-lançamentos-de-uma-planilha)
- [Entender um número que não bate](#entender-um-número-que-não-bate)

## Três ideias antes de começar

1. **Todo lançamento fica em uma conta.** Pode ser um banco, um cartão, dinheiro ou uma pessoa.
2. **No cartão, a compra conta no mês da fatura**, não no dia em que você comprou.
3. **Transferência não é gasto.** Pagar a fatura, mandar um pix de acerto e guardar no cofrinho só mudam o dinheiro de lugar.

## Lançar gastos

### Lançar um gasto

1. No **Início** ou em **Lançamentos**, aperte **N**.
2. Escreva valor, categoria e conta, em qualquer ordem: `35,90 mercado nubank`.
3. Confira os campos que o app preencheu e aperte **Enter**.

| Você escreve | O app entende |
|---|---|
| `35,90 mercado nubank` | R$ 35,90, categoria Mercado, cartão Nubank, hoje |
| `100 lazer jantar nubank` | categoria Lazer, descrição "jantar" |
| `22 uber nubank ontem` | data de ontem (também aceita `20/12`) |

- A categoria pode ser escrita pelo nome ou por um [apelido](#cadastrar-conta-cartão-ou-categoria).
- Se você não escrever a conta, vale a última que usou. Confira, porque pode ter sido uma pessoa.

### Lançar várias unidades da mesma coisa

`3*pdq 12 dinheiro` são 3 pães de queijo por R$ 12 no total (`pdq` é um apelido). O valor é sempre o da compra inteira, e o app calcula quanto saiu cada um.

### Separar uma compra em categorias

`50 compra da semana nubank = 30 mercado + 20 farmácia`

Antes do `=` vai o total; depois, os itens separados por `+`. A soma dos itens precisa dar o total.

### Criar um botão para o que lanço sempre

1. Em **Atalhos**, clique em **Novo atalho**.
2. Preencha nome, conta e categoria. Deixe o **Valor** em branco se ele muda a cada vez.
3. Clique em **Criar atalho**.

O botão aparece no lançamento rápido: clique nele, confira e aperte **Enter**.

### Lançar pelo celular

1. Só na primeira vez: em **Telegram**, clique em **Gerar link**, abra o link no celular e toque em **Iniciar**.
2. Mande uma mensagem como no lançamento rápido: `35,90 mercado nubank`. Aqui a conta é obrigatória.
3. Confira o que o bot entendeu e toque em **Salvar**.

O bot só responde com o PC ligado. Uma mensagem mandada com ele desligado espera até 24 horas e fica com a data em que você mandou.

`/resumo` mostra o mês e `/atalhos` mostra os seus botões.

## Acertar contas com pessoas

Cadastre a pessoa uma vez, em **Pessoas**, botão **Nova pessoa**. Ela funciona como uma conta de acerto:

- **Despesa** na conta dela: ela pagou por você, e você deve mais.
- **Receita** na conta dela: você pagou por ela, e deve menos.

### Registrar que alguém pagou algo por mim

Lance como um gasto comum, com o nome da pessoa no lugar da conta: `30 farmácia ana`. O valor entra nos seus gastos e no que você deve a ela.

Se é um valor fixo todo mês, cadastre em **Despesas fixas** e escolha a pessoa em **Conta ou cartão**.

### Descontar uma parte do pix que devo

Exemplo: você deve R$ 150 para a Ana, mas passou no seu cartão um fone dela, de R$ 80. A compra continua inteira na fatura, e o pix cai para R$ 70.

**Se a compra está lançada no seu cartão ou na sua conta**

1. Lance a compra normalmente: `80 fone de ouvido nubank`.
2. Em **Lançamentos**, clique na compra e depois em **Estornar**.
3. Em **Voltou para**, troque o cartão pelo nome da pessoa (na lista, a opção marcada como **Pessoa**). O campo pergunta quem vai cobrir esse valor, não onde a compra foi feita: se você deixar o cartão ou escolher um banco, o pix não muda.
4. Em **Valor do estorno**, deixe o total ou ponha só a parte dela.
5. Clique em **Registrar estorno**.

O extrato da pessoa passa a mostrar `Estorno: fone de ouvido −80,00`. Para trocar essa descrição, clique no estorno em **Lançamentos**.

A compra também deixa de pesar nos seus gastos por categoria, porque o gasto não foi seu.

**Se a compra é parcelada, ou se não há compra lançada**

1. Aperte **N** e escreva valor, motivo e pessoa: `80 fone de ouvido ana`.
2. Troque o **Tipo** para **Receita**. Em Despesa, a dívida aumentaria.
3. Clique em **Salvar**.

Na parcelada, faça um desconto por mês, com o valor da parcela. Dá para deixar todos lançados, cada um com a data do seu mês.

**Bom saber**

- Use só um dos jeitos para cada compra, senão o desconto entra duas vezes.
- A data do desconto decide o mês. Para descontar só no próximo pix, use uma data do mês que vem.
- Se o desconto for maior que a dívida, o app mostra **receber**, e a diferença abate o mês seguinte.
- Para descontar em uma linha, crie uma vez a categoria **Desconto** em **Categorias**, aba **Receitas**, botão **Novo grupo**. Depois, `80 desconto fone de ouvido ana` já vira Receita, inclusive no Telegram. Confira o tipo antes de salvar.

### Dividir ou cobrar uma conta que eu paguei

1. Lance a conta inteira: `100 lazer jantar nubank`.
2. Em **Lançamentos**, clique nela, depois em **Estornar**, e escolha a pessoa em **Voltou para**.
3. Em **Valor do estorno**, ponha a parte dela (50, para dividir ao meio) ou deixe o total, se era tudo dela.
4. Clique em **Registrar estorno**.

Só a sua parte fica nos seus gastos, e a pessoa passa a te dever R$ 50. Com mais gente, repita para cada pessoa.

Quando o dinheiro chegar, siga [Mandar o pix do mês](#mandar-o-pix-do-mês) e escolha **Ela enviou**.

### Mandar o pix do mês

1. Em **Pessoas**, clique na pessoa. O **Pendente** já inclui os descontos e o que sobrou de meses anteriores.
2. Faça o pix no app do banco. O Finance só registra, não envia dinheiro.
3. De volta ao painel da pessoa, clique em **Registrar pix** e confira o valor.
4. Confira também **Saiu de**: ele vem com a primeira conta da lista, que pode ser um cofrinho.
5. Clique em **Registrar**. O pendente vira **acertado**.

Mandou só uma parte? Mude o valor, e o resto continua pendente. Foi a pessoa que te mandou? Escolha **Ela enviou**.

### Mostrar a conta para a pessoa

No painel da pessoa, clique em **Copiar resumo** e cole na conversa. Sai assim:

```text
Ana — dezembro de 2026
+120,00 Internet
+30,00 Farmácia
−80,00 Estorno: fone de ouvido
A enviar: 70,00
```

## Cuidar do cartão

### Comprar parcelado

1. Em **Lançamentos**, clique em **Parcelar**.
2. Preencha o valor total, o número de parcelas, a conta e a data da compra.
3. Clique em **Lançar parcelas**. Cada uma entra em uma fatura.

### Pagar a fatura

1. Em **Faturas**, clique na fatura.
2. Em **De**, escolha a conta de onde saiu o dinheiro. O valor já vem com o que falta.
3. Clique em **Pagar fatura**.

O pagamento não conta como gasto de novo, porque as compras já contaram.

### Fazer a fatura bater com a do banco

1. Em **Faturas**, clique na fatura e vá até **Datas**.
2. Ponha o fechamento e o vencimento que o banco mostra e clique em **Salvar datas**. As compras se reorganizam sozinhas.
3. Se ainda não bater, compare com a lista de compras no fim do painel.

### Registrar que a loja devolveu o dinheiro

1. Em **Lançamentos**, clique na compra e depois em **Estornar**.
2. Deixe o cartão em **Voltou para**, ou escolha a conta que recebeu.
3. Confira o valor e a data e clique em **Registrar estorno**.

A fatura em que cai a data do estorno diminui, e o gasto sai da categoria. Compra parcelada não tem estorno: abra a compra e mude o valor total, ou exclua.

## Registrar dinheiro que entra

### Lançar um dinheiro que recebi

Aperte **N**, escreva `200 venda do monitor banco`, troque o **Tipo** para **Receita** e clique em **Salvar**.

Se for o reembolso de um gasto já lançado, abra o gasto e use **Estornar**, com a conta que recebeu em **Voltou para**. Assim ele diminui o gasto em vez de contar como dinheiro novo.

### Receber o salário todo mês

1. Em **Salário**, clique em **Novo salário (reajuste)**.
2. Preencha nome, bruto, líquido e início.
3. Escolha o **Dia do pagamento** e a conta em **Recebe em**. Com os dois, o salário entra sozinho todo mês.

- **Um mês veio diferente**: em **Salário**, clique no holerite daquele mês e ajuste os descontos. A receita acompanha.
- **Teve aumento**: crie outro salário com a nova data de início e deixe marcado **Encerrar o salário atual**.

## Cuidar do que se repete e do que guardo

### Cadastrar uma conta que vem todo mês

Em **Despesas fixas**, clique em **Nova despesa fixa** e preencha descrição, valor, dia e conta ou cartão. O app lança sozinho todo mês, quando você o abre.

- **Um mês veio com outro valor**: corrija só aquele lançamento, em **Lançamentos**.
- **O preço mudou**: edite a despesa fixa. Vale a partir do mês seguinte.
- **Cancelou**: ponha o último mês em **Termina em**.

Para dinheiro que entra todo mês e não é salário, use **Receitas fixas**, do mesmo jeito.

### Passar dinheiro de uma conta para outra

Em **Lançamentos**, clique em **Transferir** e preencha valor, **De** e **Para**. Se é todo mês, cadastre em **Transferências fixas**.

### Juntar dinheiro num cofrinho

1. Em **Cofrinhos**, clique em **Novo cofrinho**. Com meta e prazo, o app calcula quanto guardar por mês.
2. Para guardar, clique no cofrinho e escolha **Guardar**. O valor vem com uma sugestão: troque pelo que você guardou.
3. Em **Sai de**, escolha a conta de onde saiu o dinheiro. Se ficar em **Fora do app**, nenhuma outra conta muda.

Para usar o dinheiro, faça igual, com **Tirar**.

## Consultar e corrigir

### Descobrir quanto gastei

| Quero saber | Onde ver |
|---|---|
| Quanto gastei no mês, e com o quê | **Início**, em **Saiu** e **Para onde foi** |
| Quanto gastei com uma coisa só | **Lançamentos**: busque pelo nome, ou filtre por categoria ou marcador, e veja a soma no título |
| O que tem em uma fatura | **Lançamentos**, filtro **Fatura** |
| Quanto devo ou tenho a receber | **Pessoas**, coluna **Pendente** |
| Quanto falta das compras parceladas | **Parcelados** |
| Como foi cada mês do ano | **Ano** |
| Quanto deve sobrar nos próximos meses | **Ano**, em **Próximos meses** |

### Corrigir ou apagar um lançamento

Em **Lançamentos**, clique na linha:

- **Errei algum dado**: corrija e clique em **Salvar alterações**.
- **Lancei duas vezes**: clique em **Excluir** e em **Sim, excluir**. Se a compra tinha estorno, ele é apagado junto.
- **Quero repetir**: **Duplicar** cria outro igual, com a data de hoje.
- **Errei vários**: marque as caixinhas da tabela e mude categoria, conta ou data de todos de uma vez.

Em compra parcelada, a mudança vale para todas as parcelas.

### Cadastrar conta, cartão ou categoria

- **Conta**: em **Contas**, clique em **Nova conta**. O **Saldo inicial** é o saldo do dia em que você começou a usar o app.
- **Cartão**: igual, com o tipo **Cartão de crédito**. Preencha limite, vencimento e fechamento, senão as faturas não aparecem.
- **Categoria**: em **Categorias**, escolha a aba **Despesas** ou **Receitas** e clique em **Novo grupo** ou **Nova subcategoria**. Em **Apelidos**, ponha os nomes curtos que quer usar no lançamento rápido, como `pdq`.
- **Marcador**: em **Marcadores**, serve para acompanhar uma coisa específica, como café, dentro de uma categoria maior.

### Trazer lançamentos de uma planilha

Em **Importar**, baixe o modelo, preencha uma linha por lançamento e envie o arquivo. O app mostra tudo para você conferir antes de gravar.

### Entender um número que não bate

- **Comprei no cartão e o Saiu não mudou**: a compra caiu na fatura seguinte. Ela aparece na lista pela data, mas conta no mês que vem.
- **Paguei a fatura e o Saiu não mudou**: está certo. As compras já tinham contado.
- **A fatura tem outro mês no nome**: em **Faturas**, o nome é o mês do vencimento. A que vence em janeiro pode contar em dezembro no **Início**.
- **Mandei o pix no começo do mês, e o mês passado ainda mostra pendente**: está certo. O pix conta na data em que foi feito. Veja o mês atual.
- **O Pagou por você diminuiu**: o desconto feito com **Estornar** sai dessa coluna. Clique na pessoa para ver linha por linha.
- **Uma categoria ficou negativa**: você descontou agora uma compra que só entra na fatura do mês que vem. No mês seguinte, compensa.
- **O saldo não é o do banco**: o app soma o saldo inicial e tudo o que foi lançado até hoje. Falta algum lançamento, ou o saldo inicial está errado em **Contas**.
