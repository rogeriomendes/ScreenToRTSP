# Gerenciamento remoto — Agent e Manager

## Arquitetura atual

- O Agent continua responsável por FFmpeg, MediaMTX e pela transmissão RTSP.
- O gerenciamento remoto usa ASP.NET Core/Kestrel, separado do painel web existente.
- A API fica desativada por padrão. Ativá-la não altera a inicialização normal do streaming.
- O Manager é um aplicativo desktop WinUI 3 independente.
- O pareamento cria um token de alta entropia; o Agent persiste somente o hash do token, dentro de um arquivo protegido por DPAPI (usuário atual do Windows).
- O Manager valida o certificado HTTPS por impressão digital SHA-256 fixada manualmente. Não há aceitação indiscriminada de certificados inválidos.

## Habilitar o Agent

1. Abra ScreenToRTSP e entre em **Rede & Segurança**.
2. Marque **Permitir conexões pela rede local (HTTPS)**.
3. Marque **Ativar gerenciamento**.
4. Copie a impressão digital SHA-256 apresentada na tela.
5. Clique em **Gerar código de pareamento**. O código é copiado para a área de transferência e expira em cinco minutos.
6. No firewall do Windows, permita TCP 8890 somente no perfil de rede privada e somente a partir das redes administrativas necessárias. Não publique essa porta na Internet.

Se a opção de rede local não estiver marcada, a API aceita conexões somente em 127.0.0.1 por HTTP, adequada apenas para testes locais.

## Conectar pelo Manager

1. Abra ScreenToRTSP Manager.
2. Informe a URL HTTPS do Agent, por exemplo `https://192.168.1.20:8890`.
3. Cole a impressão digital SHA-256 mostrada pelo Agent.
4. Informe o código de pareamento e clique em **Parear este Manager**.
5. Depois do pareamento, use **Conectar / Atualizar status**, **Iniciar transmissão** e **Parar transmissão**.

O Manager rejeita HTTP para endereços que não sejam loopback. Para HTTPS, a impressão digital precisa corresponder exatamente ao certificado apresentado pelo Agent.

## API v1

| Método | Rota | Finalidade |
|---|---|---|
| POST | `/api/v1/pair` | Trocar código temporário por token |
| GET | `/api/v1/device/status` | Consultar estado do Agent |
| GET | `/api/v1/device/configuration` | Consultar configuração sem segredos |
| PUT | `/api/v1/device/configuration` | Atualizar configuração validada |
| GET | `/api/v1/devices` | Listar Managers pareados |
| DELETE | `/api/v1/devices/{deviceId}` | Revogar um Manager |
| POST | `/api/v1/stream/start` | Iniciar transmissão |
| POST | `/api/v1/stream/stop` | Parar transmissão |

Todas as rotas, exceto o pareamento inicial, exigem `Authorization: Bearer <token>`. Senhas RTSP não são exportadas nem atualizadas pelo contrato remoto.

## Limitações desta entrega

- A conexão do Manager é feita por endereço/IP informado manualmente; descoberta automática UDP/mDNS ainda não está incluída.
- A descoberta por broadcast não atravessa VLANs; o cadastro manual por IP é compatível com redes roteadas, desde que firewall e roteamento permitam a conexão.
- A tela do Manager nesta primeira entrega oferece pareamento, status e comandos de iniciar/parar. O contrato/API de configuração e revogação já existe; os controles visuais correspondentes serão ampliados depois da validação funcional inicial.
- Não há atualização remota de binários nesta etapa.
