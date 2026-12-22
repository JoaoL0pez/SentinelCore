# ADR-0002 — Interface web local e operação offline

Status: Proposto (formalização inicial, 30/11/2026).

## Contexto
Base usa HttpListener local, UI incorporada e navegador sem privilégios administrativos.

## Alternativas
Aplicação desktop compilada ou painel central obrigatório.

## Decisão proposta
Preservar UI local e execução independente; proteger API elevada, autenticação e sessão. Central futura opcional.

## Consequências
Menos dependências, mas exige validação rigorosa do servidor e da fronteira de privilégios.

## Revisão
Aprovar com mantenedor; reavaliar quando requisitos, riscos ou compatibilidade mudarem.
