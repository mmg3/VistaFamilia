const get=s=>document.querySelector(s)
async function show(cmd){
 const data=await chrome.runtime.sendMessage(cmd).catch(()=>null)
 if(!data){get('#status').textContent='Error al acceder al historial local';return}
 get('#status').textContent=data.enabled?'Registro web activo':'Registro web en pausa'

 const list=get('ul')
 list.replaceChildren()
 for(const r of data.rows){
  const li=document.createElement('li')
  li.textContent=new Date(r.time).toLocaleString()+'   ·   '+r.host
  list.append(li)
 }
 if(!data.rows.length)list.textContent='Sin visitas registradas'
}

get('#save').onclick=()=>{
 const a=document.createElement('a')
 a.href=URL.createObjectURL(new Blob([get('ul').innerText],{type:'text/plain;charset=utf-8'}))
 a.download='Sitios.txt'
 a.click()
 setTimeout(()=>URL.revokeObjectURL(a.href),5000)
}
show('read')
