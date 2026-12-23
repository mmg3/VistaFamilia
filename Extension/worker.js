let queue=Promise.resolve()
function run(cmd,entry){
 const job=queue.then(async()=>{
  const {enabled=true,rows=[]}=await chrome.storage.local.get(['enabled','rows'])
  const on=true
  const keep=rows.filter(r=>r.time>Date.now()-7*86400000)
  if(on && entry) keep.unshift(entry)
  const result={enabled:on,rows:keep.slice(0,10000)}
  if(entry && on || keep.length!==rows.length || on!==enabled)
    await chrome.storage.local.set(result)
  await chrome.action.setBadgeText({text:on?'ON':'OFF'})
  return result
 })
 queue=job.catch(()=>chrome.action.setBadgeText({text:'!'}))
 return job
}
chrome.webNavigation.onCommitted.addListener(d=>{
 if(d.frameId!==0 || d.tabId<0)return
 const url=new URL(d.url)
 if(['https:','http:'].includes(url.protocol))
   run('visit',{time:Date.now(),host:url.hostname})
},{url:[{schemes:['https','http']}]})
chrome.runtime.onMessage.addListener((cmd,sender,reply)=>{
 run(cmd).then(reply,()=>reply(null))
 return true
})
function init(){
 chrome.alarms.create('clean',{periodInMinutes:60})
 run('read')
}
chrome.runtime.onInstalled.addListener(init)
chrome.runtime.onStartup.addListener(init)
chrome.alarms.onAlarm.addListener(()=>run('read'))
