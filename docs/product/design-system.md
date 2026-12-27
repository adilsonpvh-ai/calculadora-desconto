# DESIGN-SYSTEM — Calculadora de Desconto

> Todo o conteúdo visual é **Decisão proposta** (a planilha não define identidade visual). Rótulos e mensagens de negócio vêm da planilha e não devem ser reescritos. Ver [FLOW](../architecture/fluxos.md) e [RULES](rules.md).

## 1. Princípios

1. **Resultado primeiro:** quem negocia precisa ler tabela, desconto e status sem rolar a tela.
2. **Um erro nunca depende só de cor:** ícone e texto acompanham vermelho/verde.
3. **Teclado completo:** do primeiro campo ao resultado sem mouse.
4. **Rótulos da planilha:** "Série", "Bolsa", "Acomodação", "Valor Acordo", "Acomd. + Educacional", "%Desconto Aplicado". Na Escola o campo Acomodação some e o rótulo da tabela vira "Mensalidade com bolsa"; o campo "Modo" (Internato / Escola) escolhe a fórmula.

## 2. Tipografia (Segoe UI)

| Token | Tamanho / peso | Uso |
|---|---|---|
| `fonte-titulo` | 20 px / SemiBold | Título da janela |
| `fonte-rotulo` | 13 px / SemiBold | Rótulos dos campos |
| `fonte-corpo` | 14 px / Regular | Textos, campos |
| `fonte-resultado` | 28 px / Bold | Valor de tabela e % desconto |
| `fonte-nota` | 12 px / Regular | Ajuda, rodapé |

Números do resultado com `FontFeature` de dígitos tabulares quando disponível, para não "pular" ao recalcular.

## 3. Cores (tokens)

| Token | Claro | Escuro |
|---|---|---|
| `cor-fundo` | `#F5F6F8` | `#14171C` |
| `cor-superficie` | `#FFFFFF` | `#1E232A` |
| `cor-texto` | `#1B1F24` | `#E8ECF1` |
| `cor-texto-suave` | `#5A6472` | `#A3ADBA` |
| `cor-primaria` | `#1F5FBF` | `#7FB0FF` |
| `cor-sobre-primaria` | `#FFFFFF` | `#0B1A33` |
| `cor-borda-campo` | `#6B7482` | `#7C8696` |
| `cor-sucesso` / `cor-sucesso-fundo` | `#1B6E34` / `#E6F4EA` | `#6FDB98` / `#12301D` |
| `cor-erro` / `cor-erro-fundo` | `#A8231B` / `#FDECEA` | `#FF9C93` / `#3B1513` |
| `cor-aviso` / `cor-aviso-fundo` | `#7A5000` / `#FFF4D6` | `#F2C265` / `#3A2C08` |

### Contraste calculado (WCAG 2.x)

| Par | Claro | Escuro | Mínimo |
|---|---|---|---|
| Texto / fundo | 15,31 | 15,14 | 4,5 |
| Texto suave / superfície | 6,00 | 6,96 | 4,5 |
| Sobre-primária / primária | 6,09 | 7,90 | 4,5 |
| Sucesso / fundo sucesso | 5,56 | 8,36 | 4,5 |
| Erro / fundo erro | 6,29 | 8,01 | 4,5 |
| Aviso / fundo aviso | 6,44 | 8,21 | 4,5 |
| Borda do campo / superfície | 4,72 | 4,29 | 3,0 (componentes de UI) |

Todos os pares atendem AA. Recalcular ao alterar qualquer cor.

## 4. Espaçamento, raios e elevação

| Token | Valor |
|---|---|
| `esp-1` / `esp-2` / `esp-3` / `esp-4` | 4 / 8 / 16 / 24 px |
| `raio-campo` | 6 px |
| `raio-cartao` | 12 px |
| `altura-campo` | 36 px (mínimo 32) |
| `borda-foco` | 2 px, `cor-primaria`, deslocada 2 px |
| `sombra-cartao` | leve no tema claro; borda 1 px no escuro |

## 5. Componentes

| Componente | Descrição | Estados |
|---|---|---|
| `ComboBox` (Modo, Série, Bolsa, Acomodação) | Lista fechada, sem opção vazia (a planilha tem uma; ver RN-08) | padrão, foco, aberto, desabilitado, erro |
| `CampoMonetario` (Valor Acordo) | Prefixo "R$", máscara pt-BR, alinhado à direita | vazio, preenchido, foco, erro ("Informe o Valor Acordo") |
| `CartaoResultado` | Mostra "Acomd. + Educacional" e "%Desconto Aplicado" em fonte de resultado | vazio ("—"), calculado |
| `BannerValidacao` | Faixa com ícone + mensagem original | sucesso (verde), neutro (tokens `cor-aviso`, para desconto 0%), erro (vermelho) |
| `TabelaHistorico` | `DataGrid` somente leitura, colunas: Data/hora, Modalidade, Série, Bolsa, Acomodação, Tabela, Acordo, Desconto, Status | linha, selecionada, vazia ("Nenhuma simulação salva" ou "Nenhuma simulação com esse filtro") |
| `EditorPrecos` | Modo e ano letivo; Internato: Educ./Pens. e acomodações; Escola: mensalidade; incluir, renomear e excluir séries | célula editando, inválida, salva |
| `BotaoPrimario` / `BotaoSecundario` | "Salvar no histórico", "Limpar" | padrão, hover, foco, pressionado, desabilitado |
| `AlternadorTema` | Sistema / Claro / Escuro | 3 opções |

### Mensagens do banner

| Status | Texto (fiel à planilha) | Ícone |
|---|---|---|
| Válido | Parabéns, Desconto correto! | ✔ |
| Positivo | Desconto não pode ser Positivo, Favor Corrigir! | ✖ |
| Zero (válido — Q-01 resolvida) | Sem desconto aplicado | ℹ |

## 6. Wireframe da tela principal

```text
┌──────────────────────────────────────────────────────────────┐
│ Calculadora de Desconto   [Editar preços] [Histórico] [Tema ▾]│
├──────────────────────────────────────────────────────────────┤
│  Modo         [ Internato             ▾]                      │
│  Série        [ 5º                    ▾]                      │
│  Bolsa        [ 0%                    ▾]                      │
│  Acomodação   [ Básico                ▾]                      │
│  Valor Acordo [ R$            2.179,02  ]                     │
│                                                              │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ Acomd. + Educacional          %Desconto Aplicado        │  │
│  │ R$ 2.206,00                   -1,56%                    │  │
│  └────────────────────────────────────────────────────────┘  │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ ✔ Parabéns, Desconto correto!                           │  │
│  └────────────────────────────────────────────────────────┘  │
│  [ Limpar ]                         [ Salvar no histórico ]   │
└──────────────────────────────────────────────────────────────┘
```

## 7. Acessibilidade

| Requisito | Regra |
|---|---|
| Contraste | WCAG AA (tabela acima) |
| Foco | Indicador de 2 px sempre visível |
| Ordem de Tab | Modo → Série → Bolsa → Acomodação → Valor Acordo → Limpar → Salvar → Histórico → Tema → Editar preços |
| Atalhos | `Ctrl+L` limpar, `Ctrl+S` salvar no histórico, `Ctrl+H` histórico, `Ctrl+P` editar preços |
| Leitor de tela | `AutomationProperties.Name` em todos os campos; banner com `LiveSetting="Polite"` |
| Alvo de clique | Mínimo 32 × 32 px |
| Cor | Sempre acompanhada de ícone e texto |
| Zoom | Layout suporta escala de 150% do Windows sem cortar o resultado |

## 8. Tema

Dois `ResourceDictionary` (`Claro.xaml`, `Escuro.xaml`) com as mesmas chaves; componentes usam `DynamicResource`. Padrão "Sistema" lê a configuração do Windows e a escolha fica em `parametro.tema` (`sistema`, `claro`, `escuro`).

Token adicional `cor-borda-suave` (claro `#D5D9E0`, escuro `#343B46`): só decora bordas de cartões e linhas; não carrega informação, por isso não entra na tabela de contraste. Implementação: `Temas/Claro.xaml`, `Temas/Escuro.xaml` (chaves `Brush*`) e `Temas/Estilos.xaml`.
