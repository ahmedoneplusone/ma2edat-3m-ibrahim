export function weather(day:number,month:number){
 if(day<4)return 'clear'
 if(day%8===0||day%11===0)return 'rain'
 if(day%5===0)return 'mist'
 if(day%3===0)return 'breeze'
 return ['clear','clear','spring','spring','spring','summer','summer','summer','breeze','breeze','mist','clear'][month]
}
// All motion stays in the street SVG so pausing the street also stops the weather.
export function sky(kind:string){
 if(kind==='rain'){
   const drops=Array.from({length:3},(_,z)=>{
     const lines=Array.from({length:70},(_,i)=>{
       const x=(i*137+z*193)%1570,y=(i*89+z*79)%450
       return 'M'+x+' '+y+'l-6 '+(14+z*6)
     }).join('')
     return '<g opacity="'+(.3+z*.11)+'"><animateTransform attributeName="transform" type="translate" values="105 -450;0 0" dur="'+(1.1-z*.25)+'s" repeatCount="indefinite"/><path stroke="#eefaff" stroke-linecap="round" stroke-width="'+(2+z*.6)+'" d="'+lines+'"/><path transform="translate(-105 450)" stroke="#eefaff" stroke-width="'+(2+z*.6)+'" d="'+lines+'"/></g>'
   }).join('')
   return '<rect width="1500" height="390" fill="#214375" opacity=".32"/>'+drops+Array.from({length:14},(_,i)=>`<ellipse cx="${i*101+38}" cy="${345+i%4*10}" ry="3" fill="none" stroke="#fff8dd" stroke-width="2"><animate attributeName="rx" values="0;16" begin="-${i*.24}s" dur=".85s" repeatCount="indefinite"/><animate attributeName="opacity" values=".9;0" begin="-${i*.24}s" dur=".85s" repeatCount="indefinite"/></ellipse>`).join('')
 }
 if(kind==='mist'||kind==='summer'){
   const haze=kind==='mist'
   return `<defs><radialGradient id="haze"><stop stop-color="${haze?'#f8f5ea':'#ffcf64'}" stop-opacity=".65"/><stop offset="1" stop-color="#fff4dc" stop-opacity="0"/></radialGradient></defs>`+[0,1,2].map(i=>`<ellipse cx="${i*620}" cy="${haze?310:60}" rx="640" ry="250" fill="url(#haze)"><animateTransform attributeName="transform" type="translate" values="-170 0;200 -40;-170 0" dur="${17+i*5}s" repeatCount="indefinite"/></ellipse>`).join('')
 }
 if(kind!=='breeze'&&kind!=='spring')return ''
 return Array.from({length:13},(_,i)=>`<g><animateMotion dur="${6+i%5}s" begin="-${i*1.37}s" repeatCount="indefinite" path="M-55 ${75+i*14} Q400 ${i%2?410:40} 800 182 T1570 ${220+i*9}"/><path d="M-12 0Q0 -14 12 0Q0 9 -12 0" fill="${kind==='spring'?'#ffadd1':i%2?'#ffc149':'#94ae45'}" stroke="#946333" stroke-width="1"><animateTransform attributeName="transform" type="rotate" from="0" to="360" dur="${1.3+i*.2}s" repeatCount="indefinite"/></path></g>`).join('')
}
