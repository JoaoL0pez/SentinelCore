# Servidor de teste do painel com dados simulados (apenas para validar a interface fora do Windows)
import json, time, sys, hmac, uuid
from urllib.parse import urlsplit, parse_qs
MOCK_TOKEN = "a" * 64
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
HTML = open(__import__('pathlib').Path(__file__).resolve().parent.parent / 'src' / 'ui.html', encoding='utf-8').read()
T0 = time.time()
STATE = {'id': 0, 'execucao_id': None, 'tarefa': '', 'inicio': 0, 'dur': 6}

def status():
    return {"estacao":"PC-FINANCEIRO-03","usuario":"EMPRESA\\maria","dominio":"empresa.local","modelo":"Dell Inc. OptiPlex 7090",
      "windows":"Microsoft Windows 11 Pro (build 22631)","ligadoDesde":"21/11/2026 08:12","uptimeDias":8.4,"uptimeTexto":"8 dia(s) e 10 h",
      "desligamento":"20/11/2026 23:44 - INESPERADO (queda de energia, botão ou travamento)","inesperado":True,"fastStartup":True,"notebook":False,
      "rebootPendente":True,"ramTotal":17060000000,"ramUsada":13000000000,"ramPct":76,"ramTexto":"12,11 GB de 15,89 GB","cpuPct":23,
      "discoPctLivre":18,"discoTexto":"43,20 GB livres de 237,90 GB","backup":True,
      "saude":{"valor":64,"rotulo":"Requer atenção","data":"29/11/2026 18:40"},"versao":"2.0.0","empresa":"INDICA Assessoria e Serviços"}

DIAG = {"saude":64,"rotulo":"Requer atenção","erros":2,"avisos":4,"ok":21,"relatorio":"PC-FINANCEIRO-03_2026-11-29_18-40.html",
  "itens":[{"Secao":"Identificação","Nome":"Nome do computador","Valor":"PC-FINANCEIRO-03","Status":"ok"},
           {"Secao":"Identificação","Nome":"Último desligamento","Valor":"20/11/2026 23:44 - INESPERADO","Status":"erro"},
           {"Secao":"Hardware","Nome":"Memória RAM","Valor":"76% em uso - 12,11 GB de 15,89 GB","Status":"ok"},
           {"Secao":"Hardware","Nome":"Disco: Samsung SSD 980","Valor":"SSD 238 GB - saúde: Healthy | desgaste 4% | 38 °C","Status":"ok"},
           {"Secao":"Segurança","Nome":"Antivírus: Windows Defender","Valor":"ativo, atualizado","Status":"ok"},
           {"Secao":"Segurança","Nome":"BitLocker (C:)","Valor":"desativado","Status":"aviso"}],
  "achados":[{"Categoria":"Lentidão","Problema":"Computador sem reiniciar há muito tempo","Evidencia":"Ligado há 8 dias","Solucao":"Reiniciar o computador. Oriente o usuário a usar \"Reiniciar\" pelo menos 1x por semana","Gravidade":"aviso","Correcao":"Reiniciar o computador em 2 minutos (o usuário é avisado)"},
             {"Categoria":"Travamentos","Problema":"Telas azuis (o Windows travou e reiniciou)","Evidencia":"2 nos últimos 30 dias. 0x133 (2x) = DPC_WATCHDOG_VIOLATION: driver travado","Solucao":"Atualizar drivers e Windows. Se continuar, testar a memória RAM","Gravidade":"erro","Correcao":"Abrir o Diagnóstico de Memória do Windows"},
             {"Categoria":"Impressora","Problema":"Fila de impressão travada","Evidencia":"3 documento(s) parado(s) na fila","Solucao":"Reiniciar o serviço de impressão e reenviar os documentos","Gravidade":"aviso","Correcao":"Reiniciar o serviço de impressão"}],
  "correcoes":[{"Id":1,"Descricao":"Reiniciar o computador em 2 minutos (o usuário é avisado)","Tipo":"reiniciar","Reinicia":True},
               {"Id":2,"Descricao":"Abrir o Diagnóstico de Memória do Windows (testa a RAM ao reiniciar)","Tipo":"mdsched","Reinicia":False},
               {"Id":3,"Descricao":"Reiniciar o serviço de impressão","Tipo":"reiniciar-spooler","Reinicia":False}]}
RES = {
 'diagnostico': DIAG, 'analise': DIAG,
 'desfazer': {'restaurados': 1, 'planoRestaurado': False, 'falhas': 1, 'persistenciaOk': True, 'itens': [{'Item':'Registro ficticio','Ok':True,'Resultado':'Estado original verificado'},{'Item':'Plano de energia','Ok':False,'Resultado':'Falha simulada; backup preservado'}]},
 'limpeza': {"simulacao":True,"itens":[{"Descricao":"Temporários de todos os usuários (> 1 dia)","Bytes":1.9e9,"Texto":"1,77 GB","Obs":""},
     {"Descricao":"Downloads antigos do Windows Update","Bytes":8.1e8,"Texto":"772,5 MB","Obs":""},
     {"Descricao":"Cache do Google Chrome","Bytes":0,"Texto":"0 KB","Obs":"pulado: navegador em uso"}],"total":2.7e9,"totalTexto":"2,54 GB","ganhoDisco":"2,54 GB"},
 'inicializacao': {"itens":[{"Id":1,"Nome":"SecurityHealth","Comando":"%windir%\\system32\\SecurityHealthSystray.exe","Local":"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run","Usuario":"Público","Ativo":True,"Recomendacao":"Manter","Motivo":"Segurança, VPN, gestão corporativa ou driver de hardware","Gerenciavel":True},
     {"Id":2,"Nome":"Spotify","Comando":"C:\\Users\\maria\\AppData\\Roaming\\Spotify\\Spotify.exe /minimized","Local":"HKU\\S-1-5-21-1\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run","Usuario":"EMPRESA\\maria","Ativo":True,"Recomendacao":"Pode desativar","Motivo":"Atualizador, launcher ou app pessoal: não é necessário ao ligar","Gerenciavel":True},
     {"Id":3,"Nome":"OneDrive","Comando":"\"C:\\Program Files\\Microsoft OneDrive\\OneDrive.exe\" /background","Local":"HKU\\S-1-5-21-1\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run","Usuario":"EMPRESA\\maria","Ativo":False,"Recomendacao":"Avaliar","Motivo":"Manter se a empresa usa","Gerenciavel":True}]},
}
LOG = [("titulo","Diagnóstico completo - PC-FINANCEIRO-03"),("etapa","Identificação da estação"),("detalhe","  Nome do computador: PC-FINANCEIRO-03"),
       ("erro","  Último desligamento: 20/11/2026 23:44 - INESPERADO"),("etapa","Hardware: processador, memória, discos e bateria"),
       ("detalhe","  Processador: Intel Core i5-11500 (6 núcleos / 12 threads)"),("aviso","  BitLocker (C:): desativado"),
       ("etapa","Análise: medindo CPU, memória e disco por 5 segundos"),("aviso","  [Lentidão] Computador sem reiniciar há muito tempo"),
       ("erro","  [Travamentos] Telas azuis (o Windows travou e reiniciou)"),("ok","Relatório salvo")]

def estado(desde):
    el = max(0, time.time() - STATE['inicio']) if STATE['tarefa'] else 0
    rod = bool(STATE['tarefa'] and el < STATE['dur'])
    outcome = None if rod or not STATE['tarefa'] else ('parcial' if STATE['tarefa'] == 'desfazer' else 'sucesso' if STATE['tarefa'] in RES else 'falha')
    n = len(LOG) if not rod else max(1, int(el / STATE['dur'] * len(LOG)))
    if not STATE['tarefa']: n = 0
    log = [{"h":"18:40:%02d" % i, "n":a, "m":b} for i,(a,b) in enumerate(LOG[:n])][desde:]
    return {"id":STATE['id'],"execucao_id":STATE['execucao_id'],"rodando":bool(rod),"tarefa":STATE['tarefa'],"titulo":{"limpeza":"Limpeza de arquivos","inicializacao":"Programas na inicialização"}.get(STATE['tarefa'],"Diagnóstico completo"),"etapa":LOG[min(n,len(LOG))-1][1] if n else '',
            "detalhe":"","fase":"","pct":100 if outcome == "sucesso" else int(min(99, el/STATE['dur']*100)),"segundos":int(min(el, STATE['dur'])),"log":log,"total":n,"erro":None,"cancelando":False,
            "statusExecucao": outcome, "cancelamentoSolicitado": False, "cancelavel": False,
            "resultado": None if rod else RES.get(STATE['tarefa'])}

class H(BaseHTTPRequestHandler):
    def log_message(self,*a): pass
    def send(self, obj, code=200, ctype='application/json'):
        b = (obj if isinstance(obj,str) else json.dumps(obj)).encode('utf-8')
        self.send_response(code); self.send_header('Content-Type', ctype+'; charset=utf-8'); self.send_header('Content-Length', str(len(b))); self.send_header('Cache-Control', 'no-store'); self.send_header('Referrer-Policy', 'no-referrer'); self.end_headers(); self.wfile.write(b)
    def allowed(self, public=False):
        host = f"127.0.0.1:{self.server.server_port}"
        origin = self.headers.get('Origin')
        query = parse_qs(urlsplit(self.path).query, keep_blank_values=True)
        token = self.headers.get('X-Token', '')
        valid = (self.headers.get('Host') == host and
                 (not origin or origin == 'http://' + host) and
                 not any(k.lower() == 't' for k in query) and
                 (public or (token.isascii() and hmac.compare_digest(token, MOCK_TOKEN))))
        if not valid: self.send({'erro':'Acesso negado.'}, 403)
        return valid
    def do_GET(self):
        p = urlsplit(self.path).path
        if not self.allowed(public=p in ('/', '/index.html', '/favicon.ico')): return
        if p in ('/', '/index.html'): return self.send(HTML, ctype='text/html')
        if p == '/api/ping': return self.send({'ok': True})
        if p == '/api/cancelar': return self.send({'erro':'Use POST.'},405)
        if p == '/arquivo/PC-FINANCEIRO-03_2026-11-29_18-40.html':
            return self.send('<!doctype html><title>Relatorio simulado</title><p>Dados ficticios</p>', ctype='text/html')
        if p == '/api/status': return self.send(status())
        if p == '/api/estado':
            d = int(self.path.split('desde=')[1]) if 'desde=' in self.path else 0
            return self.send(estado(d))
        if p == '/api/historico': return self.send({"itens":[{"data":"29/11/2026 18:40","tarefa":"diagnostico","titulo":"Diagnóstico completo","ok":True,"resumo":"Saúde 64/100 · 2 crítico(s) · 4 aviso(s)","duracao":48,"schema":1,"execucao_id":"7e83acbd-698b-4ebf-8863-7342e5c08aba","inicio_utc":"2026-11-29T21:39:12Z","fim_utc":"2026-11-29T21:40:00Z","metricas":{"criticos":2,"avisos":4,"desconhecidos":0,"nao_aplicaveis":0}},
            {"data":"28/11/2026 17:02","tarefa":"limpeza","titulo":"Limpeza de arquivos","ok":True,"resumo":"Liberado 3,12 GB","duracao":95,"usuario":"suporte.ti"}]})
        if p == '/api/historico/exportar':
            return self.send({'schema':1,'tipo':'historico-minimizado','janela_linhas':60,'linhas_lidas':2,'exportados':1,'omitidos_legados':1,'omitidos_invalidos':0,'omitidos_duplicados':0,'itens':[{'execucao_id':'7e83acbd-698b-4ebf-8863-7342e5c08aba','inicio_utc':'2026-11-29T21:39:12.0000000Z','fim_utc':'2026-11-29T21:40:00.0000000Z','relogio_recuou':False,'tarefa':'diagnostico','status':'sucesso','duracao':48,'cancelamento_solicitado':False,'saude':64,'saude_politica':'agrupado-v1','saude_nivel':'critico','subetapas':None,'metricas':{'criticos':2,'avisos':4,'desconhecidos':0,'nao_aplicaveis':0}}]})
        if p == '/api/relatorios': return self.send({"itens":[{"nome":"PC-FINANCEIRO-03_2026-11-29_18-40.html","data":"29/11/2026 18:40","tamanho":"18 KB","tipo":"Relatório técnico"}],"pasta":"C:\\TI\\StationCare\\relatorios"})
        if p == '/api/backup' and STATE['tarefa'] == 'desfazer' and time.time() - STATE['inicio'] >= STATE['dur']: return self.send({'itens': [], 'plano': True})
        if p == '/api/backup': return self.send({"itens":[{"Chave":"HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager\\SilentInstalledAppsEnabled","Existia":True,"Data":"28/11/2026 17:05"}],"plano":True})
        if p == '/api/config': return self.send({"config":{"Empresa":"INDICA Assessoria e Serviços","Tecnico":"","PastaRelatorio":"","WebhookUrl":""},"pasta":"C:\\TI\\StationCare\\relatorios","script":"C:\\TI\\StationCare\\StationCare.ps1"})
        self.send({"erro":"404"},404)
    def do_POST(self):
        if not self.allowed(): return
        if urlsplit(self.path).path == '/api/historico/exportar': return self.send({'erro':'Use GET.'},405)
        l = int(self.headers.get('Content-Length',0)); body = json.loads(self.rfile.read(l) or b'{}')
        if self.path == '/api/executar':
            STATE.update(id=STATE['id']+1, execucao_id=str(uuid.uuid4()), tarefa=body['tarefa'], inicio=time.time(), dur=float(sys.argv[2]) if len(sys.argv)>2 else 4)
            return self.send({"ok":True,"id":STATE["id"],"execucao_id":STATE["execucao_id"]})
        self.send({"ok":True})
if __name__ == '__main__':
    port = int(sys.argv[1])
    print(f"Mock: http://127.0.0.1:{port}/#t={MOCK_TOKEN}", flush=True)
    ThreadingHTTPServer(('127.0.0.1', port), H).serve_forever()
