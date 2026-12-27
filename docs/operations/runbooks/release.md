# Publicar e reverter uma versão
> EXECUÇÃO HUMANA · Ambiente: GitHub Releases (repositório público) · Risco: altera
> Testado em: NÃO TESTADO
Quando usar: publicar uma versão nova do instalador, ou tirar de circulação uma versão com defeito.

## Pré-requisitos
- Acesso de escrita ao repositório e `gh` autenticado.
- GitHub Actions habilitado no repositório (`.github/workflows/release.yml`).

## Passos
1. Atualize `<Version>` em `src/CalculadoraDesconto.App/CalculadoraDesconto.App.csproj`, o `MyAppVersion` padrão em `installer/CalculadoraDesconto.iss` e o `CHANGELOG.md`.
2. Rode `dotnet test -c Release`. Esperado: nenhum teste falhando.
3. [PARAR: aprovação] Leve a mudança para a `main`. O push dispara `build.yml`; confira com `gh run list --limit 3`.
4. [PARAR: aprovação] Crie e envie a tag (bash ou PowerShell): `git tag vX.Y.Z` e `git push origin vX.Y.Z`. O `release.yml` testa, publica o `.exe`, compila o instalador e cria a release com o arquivo `.sha256`.

## Verificação
1. `gh release view vX.Y.Z` lista `CalculadoraDesconto-Setup.exe` e `CalculadoraDesconto-Setup.exe.sha256`.
2. Baixe os dois e compare em PowerShell: `Get-FileHash CalculadoraDesconto-Setup.exe -Algorithm SHA256` com o conteúdo do `.sha256`.
3. Instale numa máquina de teste e faça o exemplo de [onboarding](../../00-getting-started/onboarding.md) (B.2).

## Rollback
1. [PARAR: aprovação] `gh release edit vX.Y.Z --prerelease`. O link "versão mais recente" do README volta para a release anterior.
2. Quem já instalou a versão com defeito fecha o app e roda o instalador da versão anterior, que sobrescreve o `.exe` em `C:\calculadora`.

O que o rollback **não** reverte:
- O banco `%LOCALAPPDATA%\CalculadoraDesconto\dados.db` continua na versão de schema mais nova.
- Voltar para a **1.0.0** depois de abrir uma 1.1.x: o `INSERT` do histórico da 1.0.0 não grava `modalidade`, que é obrigatória no schema 2. Pela leitura do código, salvar no histórico falha. Não testado.
- Os backups em `backup\` são só os 60 últimos (um a cada abertura com o arquivo alterado e antes de editar preços), então a cópia anterior à migração pode já ter sido descartada.
- Voltar para a **1.1.1 ou anterior** corta os backups para os 10 mais novos. Copie a pasta `backup\` antes.
