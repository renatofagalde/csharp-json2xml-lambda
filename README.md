# json-to-xml-test

API mínima em **.NET 8 / C#** rodando como **AWS Lambda** que recebe um JSON no
corpo da requisição e devolve o **XML** correspondente.

> ⚠️ **Projeto de exemplo / descartável.** Não faz parte do gestao.one.
> Deployado em DEV só para teste e exposto **via API Gateway** (HTTP API) — o
> caminho sancionado para ingress público chegar a uma Lambda. A tentativa
> inicial de Function URL público foi barrada pela SCP da organização, que
> impõe *"Lambdas must NEVER have public URLs"*.

## Endpoint

| | |
| --- | --- |
| Rota | `/any-groselhas` |
| Verbos | **todos** (GET, POST, PUT, PATCH, DELETE, ...) — via `app.Map()` sem restrição de método |
| Entrada | JSON no corpo da requisição |
| Saída | `application/xml` (UTF-8) |

A rota responde a qualquer verbo de propósito; o que importa é mandar o JSON no
corpo. Corpo vazio, JSON inválido ou JSON sem raiz única → `400 Bad Request`.

O JSON é traduzido **direto** para XML: a chave de topo vira o elemento raiz,
sem nenhuma tag `root` artificial. Como XML exige um único elemento raiz, o JSON
precisa ter **uma só chave de topo** (ex.: `{"cliente":{...}}`).

### URL pública (DEV) — via API Gateway

```
https://qs1rmdfu5j.execute-api.us-east-1.amazonaws.com/any-groselhas
```

HTTP API (API Gateway v2) `qs1rmdfu5j`, stage `$default` (auto-deploy), com rota
catch-all `$default` → Lambda. Todos os verbos caem em `/any-groselhas`.

> A rota **não tem authorizer**: é um teste isolado, não o gateway do gestao.one,
> então não há authorizer do app-cam amarrado aqui. Numa rota de produto, a
> regra manda ter o authorizer do `app-cam`.

## Como funciona

- ASP.NET Core *minimal API* hospedada como Lambda via
  `Amazon.Lambda.AspNetCoreServer.Hosting` (`LambdaEventSource.HttpApi`, que é o
  mesmo formato de payload v2.0 usado pelos Function URLs).
- Conversão JSON → XML com `Newtonsoft.Json.JsonConvert.DeserializeXmlNode`
  **sem** nome de raiz: a única chave de topo do JSON vira o elemento raiz do
  XML (translate direto, sem wrapper). Como XML exige raiz única, JSON com
  várias chaves de topo (ou array no topo) resulta em `400`.
- Saída escrita num `MemoryStream` com UTF-8 sem BOM, então a declaração sai
  `encoding="utf-8"` de verdade (e não `utf-16`).

## Exemplo

```bash
curl -X POST "https://qs1rmdfu5j.execute-api.us-east-1.amazonaws.com/any-groselhas" \
  -H "Content-Type: application/json" \
  -d '{"cliente":{"nome":"Renato","conta":12345,"ativo":true}}'
```

Resposta (a chave de topo `cliente` vira a raiz — sem wrapper):

```xml
<?xml version="1.0" encoding="utf-8"?>
<cliente>
  <nome>Renato</nome>
  <conta>12345</conta>
  <ativo>true</ativo>
</cliente>
```

Como atende todos os verbos, isto também funciona:

```bash
curl -X PUT    "https://qs1rmdfu5j.execute-api.us-east-1.amazonaws.com/any-groselhas" -d '{"a":1}'
curl -X DELETE "https://qs1rmdfu5j.execute-api.us-east-1.amazonaws.com/any-groselhas" -d '{"a":1}'
```

## Desenvolvimento

Pré-requisitos: .NET SDK (compila mirando `net8.0`) e, para deploy, o
`Amazon.Lambda.Tools` (`dotnet tool install -g Amazon.Lambda.Tools`).

```bash
# build
dotnet build -c Release

# rodar localmente (ASP.NET Core na porta padrão)
dotnet run
# -> POST http://localhost:5000/any-groselhas
```

## Deploy (DEV)

Configuração em `aws-lambda-tools-defaults.json` (profile `api-dev`, região
`us-east-1`, runtime `dotnet8`, arquitetura `arm64`).

```bash
dotnet lambda deploy-function
```

A exposição pública é feita por um HTTP API (API Gateway v2) com rota catch-all
`$default` apontando para a Lambda; a URL de invoke é colada na seção **URL
pública (DEV)** acima.

### Notas

- **Arrays** dentro do objeto raiz viram elementos repetidos:
  `{"cliente":{"itens":[1,2,3]}}` → `<itens>` repetido dentro de `<cliente>`.
- **Raiz única**: precisa de uma só chave de topo com valor objeto. Várias
  chaves de topo ou array no topo → `400`.
- Para remover tudo depois do teste: apague o HTTP API (`qs1rmdfu5j`) e a função
  Lambda `json-to-xml-test`. A role `LambdaExecutionRole` é genérica/compartilhada
  — **não** apague.
