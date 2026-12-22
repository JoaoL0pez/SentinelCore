// DESK-02: in-memory fixtures only. No transport or OS operations.
let demo = {id:0, tarefa:'', inicio:0};
const cloneDemo = x => JSON.parse(JSON.stringify(x));
async function api(path, body) {
  if (path === '/api/historico' && body === undefined) return {itens:[]};
  if (path === '/api/relatorios' && body === undefined) return {itens:[],pasta:'Simulação: sem arquivos'};
  if (path === '/api/backup' && body === undefined) return {itens:[],plano:false};
  if (path === '/api/config' && body === undefined) return {config:{},pasta:'Simulação',script:'Não disponível'};
  if (path === '/api/executar' && body && ['analise','inicializacao'].includes(body.tarefa)) {
    if (demo.tarefa && Date.now()-demo.inicio<1800) throw new Error('Simulação em andamento.');
    demo = {id:demo.id+1,tarefa:body.tarefa,inicio:Date.now()};
    return {ok:true};
  }
  if (path.startsWith('/api/estado?desde=') && body === undefined) {
    const elapsed = demo.tarefa ? Math.max(0, Date.now()-demo.inicio) : 0;
    const running = !!demo.tarefa && elapsed<1800;
    const logs = demo.tarefa ? [{h:'00:00:00',n:'info',m:'Dados fictícios — nenhuma coleta real'}] : [];
    if (demo.tarefa && !running) logs.push({h:'00:00:02',n:'ok',m:'Simulação concluída'});
    const offset = Number(path.slice('/api/estado?desde='.length));
    return {id:demo.id,tarefa:demo.tarefa,rodando:running,titulo:'Simulação '+demo.tarefa,etapa:'Mock local',detalhe:'',fase:'',pct:running?Math.floor(elapsed/18):100,segundos:Math.floor(elapsed/1000),log:logs.slice(offset),total:logs.length,erro:null,cancelando:false,statusExecucao:demo.tarefa&&!running?'sucesso':null,resultado:demo.tarefa&&!running?cloneDemo(FIX.results[demo.tarefa]):null};
  }
  if (path === '/api/cancelar' && body && demo.tarefa && Date.now()-demo.inicio<1800) throw new Error('Cancelamento real indisponível; simulação termina em segundos.');
  throw new Error('Indisponível no protótipo DESK-02. Nenhuma operação real foi executada.');
}
