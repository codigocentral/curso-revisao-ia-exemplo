# LojaApi: projeto de exemplo do curso "Revisão de código feito com IA"

API pequena de uma loja (ASP.NET Core Minimal API + SQLite + Dapper) usada nas aulas de segurança e qualidade do curso
**Revisão de código feito com IA: segurança e qualidade antes do merge**, de Diogo Costa.

O código foi escrito como um assistente de IA costuma escrever: compila, roda, os testes passam e tudo parece certo.
Mas há problemas escondidos de propósito. A tarefa do curso é abrir este projeto no Scrutin, ler os apontamentos,
decidir o que é problema de verdade e corrigir antes do merge.

O curso inteiro é feito no **Scrutin Console**, no editor e no navegador. Você não precisa digitar nenhum comando.

- Scrutin Console (instala o agente junto): <https://get.scrutin.dev>. Versão mínima do agente: **0.1.155**.
- Editor: VS Code com a extensão C# Dev Kit (ou o Visual Studio). Para os ataques das aulas 4.3 a 4.5, a extensão REST Client.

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

## Como baixar e rodar

Precisa do .NET SDK 10 (o `global.json` fixa a versão).

1. **Baixe o projeto pelo editor.** No VS Code, abra a paleta de comandos (Ctrl+Shift+P, ou Cmd+Shift+P no Mac),
   escolha "Git: Clone" e cole o endereço `https://github.com/codigocentral/curso-revisao-ia-exemplo.git`. Abra a pasta quando ele perguntar.
2. **Rode a API.** Aperte F5. A API sobe em `http://localhost:5000` e cria o arquivo `loja.db` sozinha.
   Confira no navegador: <http://localhost:5000/produtos>.
3. **Rode os testes** pelo painel Testes do editor (o ícone do frasco).
4. **Abra no Scrutin.** No Scrutin Console, "Adicionar pasta", escolha a pasta da LojaApi e clique em "Scrutinar".

No Mac, se o navegador mostrar um 403 vazio em `localhost:5000`, a API não está rodando: quem responde nessa porta é o
Receptor AirPlay do macOS.

O projeto guarda as versões exatas das dependências em `packages.lock.json`, e o Scrutin as confere contra as
vulnerabilidades conhecidas. Sem base local, ele consulta a API pública do OSV pela internet (e avisa). Para conferir
sem a lista de dependências sair do seu computador, baixe uma vez a base do NuGet (~5 MB): no Console, Projetos ›
"Bases de vulnerabilidades" › C#/.NET › "Baixar". O Console também pergunta se quer baixar a base ao abrir o projeto.

Da tag `aula-4-1` em diante (e nas branches `solucao` e `projeto-final`) os segredos não ficam mais no código, e a API
só sobe com eles configurados. Configure uma vez, em desenvolvimento, nos user-secrets do projeto `src/LojaApi`:

- Visual Studio: botão direito no projeto › "Gerenciar Segredos do Usuário".
- VS Code: a extensão ".NET Core User Secrets", que põe a mesma opção no botão direito do `.csproj`.

O arquivo que abre fica assim:

```json
{
  "Jwt:Chave": "uma-chave-longa-com-pelo-menos-32-caracteres",
  "Pagamento:ApiKey": "chave-de-teste"
}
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

Para ver o que uma aula mudou, abra o commit da tag no GitHub, por exemplo <https://github.com/codigocentral/curso-revisao-ia-exemplo/commit/aula-4-3>.
Para ir a uma tag no seu computador, clique no nome da branch na barra de baixo do VS Code e escolha a tag na lista.

## Como usar nas aulas

1. Fique na branch `main` e scrutine a pasta no Console. Anote o que ele aponta e decida o que é real.
2. Tente corrigir cada problema por conta própria antes de olhar a tag da aula.
3. Compare o seu resultado com a tag da aula ou com todas as correções de uma vez: <https://github.com/codigocentral/curso-revisao-ia-exemplo/compare/main...solucao>.
4. No projeto final, troque para a branch `projeto-final` e revise só o que mudou em relação a `solucao`. Leia o PR em
   <https://github.com/codigocentral/curso-revisao-ia-exemplo/compare/solucao...projeto-final> e, no Console, abra Revisões › "Mudanças locais" com:
   - "Comparar com": `solucao`
   - "O que revisar": "Somente commits da branch"
   - "Somente linhas alteradas": ligado

O pipeline das aulas 7.3 e 7.4 (tag `ci-exemplo`) barra o merge quando o Scrutin acha um problema critical, high ou
medium. O comando fica dentro do arquivo do pipeline, e quem roda é o servidor de CI.

Sobre a gravidade: o Scrutin só marca `critical` ou `high` o que ele consegue provar (um segredo com formato conhecido, por exemplo). O resto sai no máximo `medium`, mesmo quando o problema é sério. Por isso o CI do exemplo barra também em `medium`, e por isso você lê o código antes de decidir.

## Prefere o terminal?

Nada aqui é necessário para o curso. Para quem gosta do terminal, os mesmos passos:

| Na tela | No terminal |
| --- | --- |
| Clonar pelo VS Code | `git clone https://github.com/codigocentral/curso-revisao-ia-exemplo.git` |
| F5 e painel Testes | `dotnet run --project src/LojaApi` e `dotnet test` |
| Trocar de branch ou tag | `git switch solucao` ou `git switch --detach aula-4-3` |
| Console › Scrutinar | `scrutin local . -r` |
| Console › Baixar a base do NuGet | `scrutin vulndb download --path .` |
| Gerenciar Segredos do Usuário | `dotnet user-secrets set "Jwt:Chave" "<32+ caracteres>"` (na pasta `src/LojaApi`) |
| Console › Mudanças locais (projeto final) | `scrutin diff solucao --merge-base --changed-lines-only` |
| O comando do pipeline | `scrutin local . --no-ai -r --fail-on critical,high,medium` |

Confira a versão do agente com `scrutin --version`. A tag `base-vazia` aponta para um commit sem arquivos, útil para o
diff do projeto todo: `scrutin diff base-vazia main --metrics`. Sem `--fail-on`, o `diff` sai sempre com 0. Os dois
comandos respeitam `// scrutin-ignore-next-line`.

## Aviso

Este projeto é didático e tem falhas de segurança de propósito na branch `main`. Não use o código dela em produção.
Os valores que parecem chaves e senhas são inventados.
