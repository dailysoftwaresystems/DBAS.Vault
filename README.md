<p align="center">
  <img src="https://raw.githubusercontent.com/dailysoftwaresystems/DBAS.Vault/main/assets/logo.png" alt="DBAS.Vault" width="320">
</p>

# DBAS.Vault

A small local emulator of the secrets part of Azure Key Vault. DBAS.Base uses it wherever it runs outside the cloud: developer machines, local stacks and test pipelines. It is for local use only; in the cloud DBAS.Base talks to Azure Key Vault itself.

The Azure client library (`Azure.Security.KeyVault.Secrets`) works against it. It keeps its data in MySQL.

## Running it

The image is `dailysoftwaresystems/dbas-vault`. It serves HTTPS on port 443 with a self-signed certificate, and `/health` says whether it reaches its database. It creates the database and its tables at start; a database written by an earlier version is used as it is.

| Setting | Meaning |
|---|---|
| `APIEnvironment__Environment` | `LocalApp`, `ProdApp`, `LocalTest` or `ProdTest` |
| `APIEnvironment__DatabaseHost`, `__DatabasePort`, `__DatabaseUser`, `__DatabasePassword` | The MySQL server |
| `APIEnvironment__EncryptValues` | Whether values are encrypted in the database |
| `APIEnvironment__Secret` | The key that signs the tokens and encrypts the values |
| `APIEnvironment__JWTIssuer`, `__JWTAudience`, `__ValidateIssuerSigningKey` | How tokens are issued and checked |
| `APIEnvironment__KeyVaultAPIUrl` | The vault's own address |
| `APIEnvironment__Accounts__<n>__Account`, `__Token` | Accounts created at start, `<n>` from 0 |

Every secret belongs to an account. An account is created at start by the settings above, or by the accounts endpoint, and its token goes in the `Authorization: Bearer` header of every other request.

## What it answers

| Request | Answer |
|---|---|
| `POST /accounts` with `{"Name": "<name>"}` | 200, the account; `ClientSecret` is its token |
| `GET /accounts` | 200, the token's account |
| `DELETE /accounts` | 200; deletes the account and its secrets |
| `PUT /secrets/<name>` with `{"value": "<value>"}` | 200, the secret; every write is a new version |
| `GET /secrets/<name>` | 200, the last version |
| `GET /secrets/<name>/<version>` | 200, that version |
| `DELETE /secrets/<name>` | 200, the deleted secret |
| A secret or version that does not exist or was deleted, on `GET` or `DELETE` | 404, in Azure's shape |
| No token, or a bad one | 401 |
| Any unexpected error | 500 |

The 404:

```json
{"error":{"code":"SecretNotFound","message":"A secret with (name/id) <name> was not found in this key vault."}}
```

Where it differs from Azure:

- A delete is final, as in a vault without soft delete: the answer has no `recoveryId`, so the client library's delete operation completes at once, and the name can be written again. There is no `/deletedsecrets`.
- A name holds up to 64 characters (Azure: 127).
- Only the value of a secret is kept: content type, tags and attributes are not.
- The `api-version` is accepted and not read.

## Tests

```
dotnet test DBAS.Vault.Test/DBAS.Vault.Test.csproj --filter "FullyQualifiedName~LocalSecretAnswersTest|FullyQualifiedName~EncryptionTest|FullyQualifiedName~ConnectionStringTest"
```

runs what needs no database, with the API hosted in the test process. The whole suite needs MySQL and a running vault; the PR pipeline provides both (label the pull request `Run Pipes`).

## Version

`<Version>` in `DBAS.Vault/DBAS.Vault.csproj`. To release, run the **Deploy** action from `main`: it releases that version, or the next patch number if that version is already out. The image is published as that version, `stable` and `latest`, with a GitHub release.
