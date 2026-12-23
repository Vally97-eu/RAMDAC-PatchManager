const main = document.querySelector('main')
const footer = document.querySelector('footer')
const variants = {A:'Guida', B:'Percorso', C:'Piano'}
const phases = ['Attività','Ricerca','Selezione','Orario','Verifiche','Conferma','Esecuzione','Esito']
const packages = ['Aggiornamento cumulativo Windows','Aggiornamento .NET']
const tasks = [
 ['Aggiornamento locale','Cerca e installa aggiornamenti su DEMO-01'],
 ['Prepara archivio portatile','Raccogli i pacchetti sul PC tecnico'],
 ['Installa offline','Usa un archivio già trasferito'],
 ['Pianificazione','Gestisci gli interventi futuri'],
 ['Cronologia','Consulta le sessioni precedenti']
]
const times = ['Adesso','Oggi alle 22 (ora simulata)']
const initial = () => ({step:0, selected:[true,false], time:0, reboot:false, connected:false, verified:false})
let plan = initial()
let variant = new URLSearchParams(location.search).get('variant')
if (!Object.keys(variants).includes(variant)) variant = 'A'

function selection(){
 return packages.filter((_,i)=>plan.selected[i]).join(' e ') || 'Nessun aggiornamento'
}
function summary(){
 return `<b>${selection()}</b><p>${times[plan.time]} · Riavvio ${plan.reboot?'autorizzato':'non autorizzato'}</p>`
}
function home(){
 const list = tasks.map(([title,hint],i)=>`<button class="task ${i?'':'primary'}" data-task="${i}">${title}<small>${hint}${i?' · Fuori prova':''}</small></button>`)
 if(variant==='B') return `<p>Intervento guidato</p>${list[0]}<details open><summary>Altre attività</summary>${list.slice(1).join('')}</details>`
 return `<div class="${variant==='A'?'grid':''}">${list.join('')}</div>`
}
function check(id,text,value){
 return `<label><input type="checkbox" id="${id}" ${value?'checked':''}> ${text}</label>`
}
function content(){
 const blocked = plan.selected[0]
 switch(plan.step){
 case 0: return home()
 case 1: return 'Cerca gli aggiornamenti disponibili sul server locale. La ricerca simulata non installa nulla.'
 case 2: return 'Due aggiornamenti disponibili. Seleziona almeno una voce.' +
   packages.map((name,i)=>check('pkg'+i,name+(i?' · 1 GB':' · 3 GB'),plan.selected[i])).join('')
 case 3: return `<label>Quando installare? <select id="time">${times.map((t,i)=>`<option ${i===plan.time?'selected':''}>${t}</option>`).join('')}</select></label>
   ${check('reboot','Autorizzo il riavvio del server dopo l’installazione',plan.reboot)}
   <p>Il riavvio interrompe RDP e Supremo. Senza autorizzazione dovrai riavviare manualmente per completare la verifica.</p>`
 case 4: return `<p><b>Download su D · 200 GB liberi</b> — copia possibile (${+plan.selected[0]*3 + Number(plan.selected[1])} GB).</p>
   <p><b>Installazione su C · 7 GB liberi</b> — spazio stimato per il piano fittizio ${+plan.selected[0]*9 + Number(plan.selected[1])*2} GB.</p>
   <p class="${blocked?'warn':'ok'}">${blocked?'Installazione bloccata. D non aumenta lo spazio di sistema. Libera spazio su C oppure scegli solo .NET.':'Spazio stimato sufficiente per .NET. Il controllo non garantisce il successo.'}</p>`
 case 5: return summary()+`<p class="warn">${plan.reboot?'Il server si riavvierà. La connessione remota si interromperà. Riconnettiti per verificare l’esito.':'Nessun riavvio automatico. Esito in attesa fino al riavvio manuale e alla verifica.'}</p>`
 case 6: return summary()+'<p>Sessione DEMO-06 · Orario raggiunto nella simulazione.</p><p>Download completato. Installazione in corso…</p>'
 case 7: return plan.verified ? '<p class="ok">Completamento verificato nella simulazione. .NET risulta installato dopo il riavvio.</p>' :
   `<p class="warn">Esito in attesa di verifica</p>${plan.connected?'Connessione ripristinata. Verifica lo stato del pacchetto.':plan.reboot?'Riavvio simulato. Collegamento interrotto. Riconnettiti a DEMO-01.':'Installazione da completare. Simula il riavvio manuale e la riconnessione.'}`
 default: return 'Attività fuori prova. In UI-01 puoi provare l’aggiornamento locale dalla schermata Attività.'
 }
}
function controls(){
 const s = plan.step
 if(!s) return 'Seleziona un’attività per iniziare.'
 if(s>7) return '<button data-go="0">Torna alle attività</button>'
 const next = ['', 'Cerca aggiornamenti','Scegli orario','Verifica piano',
  plan.selected[0]?'Modifica selezione':'Rivedi piano','Conferma simulazione',
  plan.reboot?'Simula riavvio':'Concludi installazione',
  plan.verified?'Nuovo intervento':plan.connected?'Verifica esito':plan.reboot?'Simula riconnessione':'Simula riavvio manuale e rientro']
 return (s<6?`<button data-go="0">Attività</button>${s>1?`<button data-go="${s-1}">Indietro</button>`:''}`:'')+
  `<button class="primary" id="next">${next[s]}</button>`
}
function render(){
 const s = plan.step
 const title = phases[s] || tasks[s-7][0]
 const path = phases.map((name,i)=>`<div ${i===s?'aria-current="step"':''}>${i||'•'} ${name}</div>`).join('')
 const body = `<section>
  <div class="phase">${s>0 && s<=7?'Aggiornamento locale · Fase '+s+' di 7':'RAMDAC · UI-01'}</div>
  ${variant==='A' && s>0 && s<=7?`<progress value="${s}" max="7" aria-label="Fase"></progress>`:''}
  <h1 tabindex="-1">${s?title:'Cosa vuoi fare?'}</h1>
  ${content()}<div role="alert"></div>
  ${s>0 && s<=7?`<details><summary>Dettagli avanzati</summary>DEMO-01 · Windows Server · Dati fittizi
  <p>Cache D · Sistema C · Stime di prova, inclusi file temporanei</p>${s>=2?summary():''}</details>`:''}
 </section>`
 const layouts = {
  A:body,
  B:`<aside>${s<=7?path:'Fuori prova'}</aside>${body}`,
  C:`${body}<aside><b>Piano locale</b><hr>${s>=2&&s<=7?summary():'Apri la ricerca per scegliere gli aggiornamenti.'}<hr><small>C · 7 GB liberi<br>D · 200 GB liberi</small></aside>`
 }
 main.innerHTML = `<article class="${variant}">${layouts[variant]}</article>`
 footer.innerHTML = controls()
 document.querySelector('output').textContent = variant+' · '+variants[variant]
 main.scrollTop = 0
 main.querySelector('h1').focus({preventScroll:true})
}
function advance(){
 const s = plan.step
 if(s===2 && !plan.selected.some(Boolean)){
  main.querySelector('[role=alert]').textContent = 'Seleziona almeno un aggiornamento per continuare.'
  document.querySelector('#pkg0').focus()
  return
 }
 if(s===4 && plan.selected[0]) plan.step = 2
 else if(s<7) plan.step++
 else if(!plan.connected) plan.connected = true
 else if(!plan.verified) plan.verified = true
 else plan = initial()
 render()
}
function cycle(delta){
 variant = Object.keys(variants)[(variant.charCodeAt(0)-65+delta+3)%3]
 const url = new URL(location.href)
 url.searchParams.set('variant',variant)
 history.replaceState(null,'',url)
 const expanded = main.querySelector('details')?.open
 render()
 if(expanded && main.querySelector('details')) main.querySelector('details').open = true
}
document.addEventListener('keydown',e=>{
 if(e.target.matches('input,textarea,select') || e.target.isContentEditable || e.altKey || e.ctrlKey || e.metaKey) return
 if(['ArrowLeft','ArrowRight'].includes(e.key)){
  e.preventDefault()
  cycle(e.key==='ArrowRight'?1:-1)
 }
})
document.addEventListener('click',e=>{
 const button = e.target.closest('button')
 if(!button) return
 const {task,go,shift} = button.dataset
 if(shift) return cycle(+shift)
 if(button.id==='next') return advance()
 plan.step = task===undefined?+go: +task?7+Number(task):1
 render()
})
main.addEventListener('change',({target})=>{
 if(target.id==='time') plan.time = target.selectedIndex
 else if(target.id==='reboot') plan.reboot = target.checked
 else plan.selected[Number(target.id.slice(-1))] = target.checked
 const open = main.querySelector('details').open
 render()
 main.querySelector('details').open = open
 document.getElementById(target.id).focus()
})
render()
