import { definePlugin } from 'millennium';
import { useState,useEffect } from 'react';
const states={offline:'仅本机',empty:'尚无存档',ok:'已是最新',checking:'正在同步',pending:'等待同步',playing:'游戏中',error:'同步失败',conflict:'存档冲突',idle:'待检查'};
function Status({id,Row,Icon,iconClass,styleName}){
 const [result,update]=useState({id:'',value:'idle'});
 useEffect(()=>{
  let live=true;
  async function poll(){
   let value='error';
   try{value=await backend.cloudStatus(id)}catch{}
   if(live)update({id,value});
  }
  poll();const timer=setInterval(poll,3500);
  return ()=>{live=false;clearInterval(timer)};
 },[id]);
 const key=result.id===id?result.value:'idle';
 return <Row classNames={styleName} force_icon={true} icon={<Icon className={iconClass} uploaded={key==='ok'} error={key==='error'||key==='conflict'} />} label="云状态" strTooltip="SoulsCloud · OneDrive 上次检查结果。点击查看本地历史存档" on_click={()=>backend.showHistory(id)}>{states[key]||states.idle}</Row>;
}
/** @ffi */
export const Souls={Status};
export default definePlugin(()=>({title:'SoulsCloud',content:<div>OneDrive · 黑暗之魂 II 原罪学者、黑暗之魂 III。点击游戏页云状态可以回档。</div>}));
