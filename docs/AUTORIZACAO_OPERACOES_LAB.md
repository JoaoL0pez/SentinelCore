# DESK-04D — autorização de operações em memória

## Decisão e escopo
Consulta sem elevação; operações administrativas futuras via broker temporário com UAC nativo conforme política, não senha própria. Consentimento UAC não prova autorização da ação ou vínculo à TI; avaliar política opcional de grupo e acesso à interface. O simulador não consulta tokens, executa ações, abre pipe ou modifica o contrato IPC. GUIDs e indicadores são fixtures fornecidas diretamente pelo teste, não credenciais nem dados aceitos de UI/JSON.

## Catálogo fechado
- RestartSpooler: exemplo de reinício do serviço de impressão, sem parâmetros. Risco contextual moderado; preservar fila, verificar atividade e autorização. Teste real adiado pelo mantenedor.
- UpdateDefender: exemplo de solicitação de atualização oficial, sem parâmetros. Respeitar política e modo de operação. Não desabilitar proteção ou criar exclusões. Não consulta atualidade das assinaturas nesta etapa.

## Regras do modelo
Cada solicitação tem ID, operação fixa, solicitante, logon, sessão e instância fictícios. Aprovação separa autorizador e identidade efetiva, que devem coincidir para estes exemplos de escopo de máquina. Administrador, identidade verificada, aprovação explícita e política permissiva são condições cumulativas; ausência nega. Solicitante pode ser diferente do autorizador. Não há parâmetros livres ou sessão administrativa reutilizável. A autorização é válida por 60 segundos fictícios, vinculada a todos os campos, revalidada no consumo e consumida uma única vez sob lock. Divergência, expiração, cancelamento ou revogação inutilizam o registro. Relógio regressivo é rejeitado. Limite de 64 registros por instância, incluindo consumidos, sem descarte que permita replay; ao atingir limite negar novas concessões. Resultado Simulated não representa execução nem sucesso de reparo.

## Limites e próximos gates
Não há credenciais reais, validação Windows de grupo, autenticação de IPC, UAC, persistência, auditoria, execução ou autorização de produção. GUIDs não são prova de identidade; relógio e evidência devem vir de fontes confiáveis no futuro. Replay entre reinícios/instâncias, esgotamento seguro de recursos, vínculo de aprovação ao broker real, armazenamento e auditoria exigem desenho adicional (DESK-04E/SVC/SEC). Gates C/ISO-08, Foundation e homologação isolada permanecem. Não iniciar spooler real ou alterar Defender para aprovar esta etapa.
