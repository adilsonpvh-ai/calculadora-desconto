# SECURITY — Segurança de um app local e offline

> Modelo de ameaças simples. Tudo aqui é **Decisão proposta**; o produto não possui rede, servidor nem contas (requisito do usuário). Ver [DATABASE](../architecture/banco-de-dados.md), [ARCHITECTURE](../architecture/overview.md) e [QUALITY](quality.md).

## 1. Ativos e premissas

| Ativo | Sensibilidade |
|---|---|
| Tabelas de preços (`serie`, `acomodacao`, `bolsa`) | Média: alterar preços muda resultados de negociação |
| Histórico (`simulacao`) | Média: mostra descontos concedidos |
| Nome do aluno | Não existe (Q-04: não guardar) |
| Executável | Alta: se adulterado, afeta todos os cálculos |

Premissas: uso por pessoas da instituição em computador Windows gerenciado; sem acesso remoto ao `.db`; sem dados bancários ou documentos.

## 2. Modelo de ameaças

| ID | Ameaça | Impacto | Mitigação |
|---|---|---|---|
| A-01 | Edição manual do `.db` ou do preço por pessoa não autorizada | Descontos calculados sobre preços errados | Permissões do Windows na pasta do usuário (Q-10: sem senha); `CHECK` no banco; backup |
| A-02 | Corrupção do arquivo (queda de energia, disco) | Perda de preços/histórico | `integrity_check`, backup automático, transações |
| A-03 | Executável substituído por versão maliciosa | Execução de código | Assinatura de código; distribuir com hash SHA-256 |
| A-04 | Entrada maliciosa ou inválida (texto no campo de valor, SQL) | Falha ou injeção | Validação e SQL parametrizado (CD-06) |
| A-05 | Vazamento de dados pessoais por exportação CSV | Exposição de alunos | Exportar só sob ação do usuário; avisar; sem nome por padrão |
| A-06 | Dependência vulnerável | Exploração | `dotnet list package --vulnerable`; atualizar |
| A-07 | Telemetria ou rede indevida | Saída de dados | Nenhuma chamada de rede (CA-06) |
| A-08 | Logs com dados sensíveis | Vazamento | Log local sem valores pessoais |

## 3. Controles

### 3.1 Integridade e permissões de arquivo

- Dados em `%LOCALAPPDATA%\CalculadoraDesconto\`, pasta do perfil do usuário (herda ACL: acesso do próprio usuário, SYSTEM e administradores).
- Não gravar em `Program Files` nem em pastas compartilhadas.
- Abrir o banco com `PRAGMA foreign_keys = ON` e transações curtas.
- Verificar `PRAGMA integrity_check` na abertura; falha leva ao fluxo de restauração (FLOW §4).

### 3.2 Sem rede e sem telemetria

- Nenhuma referência a `HttpClient`, sockets ou serviços de análise; checar em revisão (RULES §2.4).
- Verificação de release: monitor de rede durante uma sessão completa (CA-06).
- Sem atualização automática pela internet; atualização manual (§7).

### 3.3 Validação de entrada

| Campo | Regra |
|---|---|
| Valor Acordo | Número decimal pt-BR, > 0, limite superior técnico (Decisão proposta: 9.999.999,99) |
| Série/Bolsa/Acomodação | Apenas itens existentes nas tabelas |
| Preços editados | ≥ 0; acomodação > 0 |
| Caminho de exportação | Escolhido via diálogo do sistema |

SQL sempre parametrizado; nenhuma string de usuário vai para comandos do sistema.

## 4. Backup

| Item | Proposta |
|---|---|
| Automático | Cópia do `dados.db` ao abrir (se o arquivo mudou) e antes de migrar/editar preços; manter 60 |
| Manual | Botão "Fazer backup agora" e "Restaurar" |
| Local | `backup\` na mesma pasta; orientar cópia periódica para outro disco |
| Teste | Restauração testada a cada release (QUALITY §6) |

## 5. Proteção de dados pessoais (LGPD)

**Q-04 resolvida: o sistema não guarda nome do aluno.** A seção abaixo fica como referência caso isso mude no futuro; nada dela está ativo.

| Ponto | Medida |
|---|---|
| Necessidade | Só incluir se uma decisão futura reabrir Q-04; coletar o mínimo (nome ou iniciais) |
| Finalidade | Identificar a simulação; não usar para outro fim |
| Minimização | Campo opcional; sem CPF, endereço ou documentos |
| Retenção | Opção de excluir simulações; definir prazo com a instituição |
| Acesso | Computador com login individual do Windows; considerar BitLocker |
| Criptografia do arquivo | Opcional (SQLCipher) se a política da instituição exigir; adiciona complexidade |
| Exportação | CSV com aviso de dado pessoal |
| Direitos do titular | Processo da instituição deve conseguir localizar e excluir o registro |

## 6. Assinatura do executável e SmartScreen

- Sem assinatura, o Windows SmartScreen pode alertar ("O Windows protegeu o computador"). Isso é esperado até a Fase 4.
- Proposta: certificado de assinatura de código; `signtool sign` com carimbo de data/hora; verificar com `signtool verify /pa`.
- A reputação do SmartScreen pode levar tempo mesmo com assinatura.
- Publicar o SHA-256 do `.exe` junto à versão: `Get-FileHash CalculadoraDesconto.exe -Algorithm SHA256`.

## 7. Atualização segura

1. Distribuir o novo `.exe` por canal interno confiável, com hash.
2. Substituir o executável antigo; o banco é preservado.
3. Migrações são idempotentes e precedidas por backup.
4. Registrar a versão em "Sobre"; manter a anterior para rollback.

## 8. Dependências

| Prática | Comando / ação |
|---|---|
| Vulnerabilidades | `dotnet list package --vulnerable --include-transitive` em cada release |
| Desatualizados | `dotnet list package --outdated` |
| SBOM | Gerar em CycloneDX (ex.: ferramenta `CycloneDX` para .NET) e guardar por versão |
| Mínimo de pacotes | `Microsoft.Data.Sqlite`, opcional `CommunityToolkit.Mvvm`, xUnit nos testes |
| Fixar versões | Versões explícitas no `.csproj`; revisar ao atualizar |

## 9. Checklist de segurança por release

- [ ] Sem chamadas de rede
- [ ] Sem vulnerabilidades altas em dependências
- [ ] Hash SHA-256 registrado
- [ ] Assinatura verificada (Fase 4)
- [ ] Backup/restauração testados
- [ ] Logs sem dados pessoais
