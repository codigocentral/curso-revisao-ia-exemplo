# LojaApi: projeto de exemplo do curso "Revisão de código feito com IA"

API pequena de uma loja (ASP.NET Core Minimal API + SQLite + Dapper) usada nas aulas de segurança e qualidade do curso
**Revisão de código feito com IA: segurança e qualidade antes do merge**, de Diogo Costa.

O código foi escrito como um assistente de IA costuma escrever: compila, roda, os testes passam e tudo parece certo.
Mas há problemas escondidos de propósito. A tarefa do curso é abrir este projeto no Scrutin, ler os apontamentos,
decidir o que é problema de verdade e corrigir antes do merge.

Para instalar o Scrutin Console: <https://get.scrutin.dev>

**Versão mínima do Scrutin: 0.1.155** (a base local de vulnerabilidades das dependências, e o `scrutin diff` com o mesmo resultado do `scrutin local`: regras AST, gravidade, corte de ruído, dependências, `// scrutin-ignore-next-line` e `--fail-on`). Confira com `scrutin --version`.

## O que tem no projeto

```
src/LojaApi/
  Program.cs                 configuração: autenticação JWT, CORS, injeção de dependência
  Auth/TokenService.cs       geração do JWT e do token de redefinição de senha
  Data/Db.cs                 conexão com o SQLite e criação das tabelas
  Endpoints/                 rotas: produtos, clientes, login, pedidos, upload de foto
  Services/                  senha, pagamento, e-mail e fechamento de pedido
testes/LojaApi.Testes/       testes xUnit
```

Rotas principais: `GET /produtos?busca=`, `POST /clientes`, `POST /login`, `POST /pedidos` (exige token),
`POST /produtos/fotos` (upload).

## Como rodar

Precisa do .NET SDK 10 (o `global.json` fixa a versão).

```bash
dotnet build
dotnet test
dotnet run --project src/LojaApi
```

A API sobe em `http://localhost:5000` (ou na porta que o `dotnet run` mostrar) e cria o arquivo `loja.db` sozinha.

O projeto guarda as versões exatas das dependências em `packages.lock.json`, e o Scrutin as confere contra as
vulnerabilidades conhecidas. Sem base local, ele consulta a API pública do OSV pela internet (e avisa). Para conferir
sem a lista de dependências sair do seu computador, baixe uma vez a base do NuGet (~5 MB):

```bash
scrutin vulndb download --path .
```

No Scrutin Console, ele pergunta se quer baixar a base ao abrir o projeto.

Na branch `solucao` (e em `projeto-final`) os segredos não ficam mais no código. Configure uma vez, em desenvolvimento:

```bash
cd src/LojaApi
dotnet user-secrets set "Jwt:Chave" "uma-chave-longa-com-pelo-menos-32-caracteres"
dotnet user-secrets set "Pagamento:ApiKey" "chave-de-teste"
```

Em produção use variáveis de ambiente: `Jwt__Chave` e `Pagamento__ApiKey`.

## Mapa das branches

| Branch | O que é |
| --- | --- |
| `main` | O projeto com 13 problemas plantados. É o ponto de partida das aulas 4 e 6. |
| `solucao` | Saindo de `main`, um commit por problema corrigido, cada um com sua tag. Termina com o CI de exemplo. |
| `projeto-final` | Saindo de `solucao`, a feature "cupons de desconto", escrita como um PR de agente de IA. Revise antes de aceitar. |

## Tags por aula (branch `solucao`)

| Tag | Aula | O que muda |
| --- | --- | --- |
| `aula-4-1` | 4.1 | Chave do JWT sai do código |
| `aula-4-2` | 4.2 | Chave de API do gateway sai do `appsettings.json` |
| `aula-4-3` | 4.3 | Busca de produtos com parâmetro no Dapper |
| `aula-4-4` | 4.4 | Upload seguro de arquivo (path traversal) |
| `aula-4-5` | 4.5 | Validação do token JWT ligada |
| `aula-4-6` | 4.6 | Hash de senha com PasswordHasher |
| `aula-4-7` | 4.7 | Token gerado com RandomNumberGenerator |
| `aula-4-8` | 4.8 | Dependência vulnerável: SQLite nativo atualizado e alerta do NuGet de volta |
| `aula-6-1` | 6.1 | Exceção deixa de ser engolida |
| `aula-6-2` | 6.2 | Método que faz tudo vira métodos pequenos |
| `aula-6-3` | 6.3 | Teste vazio vira teste de verdade |
| `aula-6-4` | 6.4 | Sem `.Result` e sem `async void` |
| `aula-6-5` | 6.5 | Log sem dado sensível |
| `ajuste-1`, `ajuste-2` | | Ruídos que sobram depois das correções e como decidir sobre cada um |
| `ci-exemplo` | | GitLab CI e GitHub Actions que barram o merge por gravidade |

Para ver o que uma aula mudou: `git show aula-4-3`. Para voltar ao estado antes dela: `git checkout aula-4-3~1`.

## Como usar nas aulas

1. Faça checkout de `main` e abra a pasta no Scrutin. Anote o que ele aponta e decida o que é real.
2. Tente corrigir cada problema por conta própria antes de olhar a tag da aula.
3. Compare o seu resultado com `git diff main solucao` ou com a tag da aula.
4. No projeto final, faça checkout de `projeto-final` e revise só o que mudou em relação a `solucao`:

```bash
scrutin diff solucao --merge-base --changed-lines-only
```

Para analisar o projeto inteiro pelo terminal: `scrutin local . --no-ai -r`.
A tag `base-vazia` aponta para um commit sem arquivos, útil para o diff do projeto todo:
`scrutin diff base-vazia main --metrics`.

Para barrar por gravidade (código de saída 1 se achar critical, high ou medium), tanto o `local` quanto o `diff` aceitam `--fail-on critical,high,medium`.
Sem essa opção o `diff` sai sempre com 0. O `diff` respeita `// scrutin-ignore-next-line`, como o `local`.

Sobre a gravidade: o Scrutin só marca `critical` ou `high` o que ele consegue provar (um segredo com formato conhecido, por exemplo). O resto sai no máximo `medium`, mesmo quando o problema é sério. Por isso o CI do exemplo barra também em `medium`, e por isso você lê o código antes de decidir.

## Aviso

Este projeto é didático e tem falhas de segurança de propósito na branch `main`. Não use o código dela em produção.
Os valores que parecem chaves e senhas são inventados.
