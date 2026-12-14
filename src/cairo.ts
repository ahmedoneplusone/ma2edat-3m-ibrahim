import {sky} from './weather'
import { traffic } from './neighborhood'

function lights(){
 return Array.from({length:12},(_,i)=>{
 const x=60+i*126,y=42+37*Math.sin(Math.PI*i/11)
 return `<g transform="translate(${x} ${y})"><g>
 <animateTransform attributeName="transform" type="rotate" values="-9;8;-9" begin="-${i*.2}s" dur="3.3s" repeatCount="indefinite"/>
 <path d="M0 0V17M-9 24L0 14L9 24L7 45H-7Z" stroke="#833b22" stroke-width="3" fill="${i%2?'#ffb820':'#e64a36'}"/>
 <ellipse cy="33" rx="6" ry="9" fill="#fff9a1"/><circle cy="33" r="20" fill="#ffcd5680"/></g></g>`
 }).join('')
}
function streetCat(){
 return `<g data-secret="cat" transform="translate(0 372)"><animateTransform attributeName="transform" type="translate" values="-65 372;490 372;490 372;1590 372;1590 372" keyTimes="0;.16;.3;.78;1" dur="26s" repeatCount="indefinite"/>
 <ellipse rx="42" ry="6" fill="#461b2055"/>
 <g stroke="#753a21" stroke-width="3" fill="#e99530">
 <path d="M-18 -20Q-44 -23 -39 -48T-51 -66" stroke="#e38a23" stroke-linecap="round" stroke-width="10" fill="none"><animate attributeName="d" values="M-18 -20Q-44 -23 -39 -48T-51 -66;M-18 -20Q-51 -18 -49 -42T-57 -50;M-18 -20Q-44 -23 -39 -48T-51 -66" dur="1.5s" repeatCount="indefinite"/></path>
 ${[-17,14].map(x=>[-1,1].map(s=>`<g transform="translate(${x} -19)"><path d="M-4 0L-3 18Q7 21 5 15L4 0"><animateTransform attributeName="transform" type="rotate" values="${s*28};${-s*28};${s*28}" dur=".55s" repeatCount="indefinite"/></path></g>`).join('')).join('')}
 <ellipse cy="-22" rx="26" ry="13"/>
 <path d="M9 -32L9 -54L19 -47Q25 -50 32 -46L42 -51L39 -28Q23 -13 9 -32"/>
 <circle cx="27" cy="-31" r="8" fill="#fff0cd" stroke="none"/>
 <path d="M18 -40v3M34 -40v3M26 -34h3" stroke-linecap="round"/></g></g>`
}
export function cairo(zone:number,night=false,weather='clear') {
 return `<svg viewBox="0 0 1500 450" preserveAspectRatio="none" aria-hidden="true">
 <image href="/art/lane${zone}.webp" width="1500" height="388" preserveAspectRatio="none"/>
 <rect y="387" width="1500" height="63" fill="#724748"/>
 <rect width="1500" height="390" fill="${night?'#091354':'#ffb126'}" opacity="${night?.48:.08}"/>
 <path d="M0 38Q750 121 1500 38" stroke="#552d24" stroke-width="3" fill="none"/>
 ${night?lights():Array.from({length:17},(_,i)=>`<g transform="translate(${50+i*87} ${42+38*Math.sin(i*Math.PI/16)})">
 <g><animateTransform attributeName="transform" type="skewX" values="-8;16;-8" dur="2.7s" begin="-${i*.14}s" repeatCount="indefinite"/>
 <path fill="#dc3829" d="M0 0h43v9H0z"/><path fill="#fff" d="M0 9h43v9H0z"/><path fill="#24212c" d="M0 18h43v9H0z"/><circle cx="21" cy="13" r="3" fill="#e5ac33"/></g></g>`).join('')}
 <g data-secret="bus" opacity=".96"><animateTransform attributeName="transform" type="translate" values="1750 351;1080 351;1080 351;-160 351;-160 351" keyTimes="0;.15;.33;.58;1" dur="22s" repeatCount="indefinite"/>
 <ellipse rx="103" ry="6" fill="#502640" opacity=".4"/>
 <image href="/art/microbus.webp" transform="scale(-1 1)" x="-107" y="-111" width="214" height="112"/></g>
 ${traffic()}
 ${streetCat()}
 ${sky(weather)}
 <rect id="sunrise" width="1500" height="390" fill="#ff9d39" opacity="0"/>
 </svg>`
}
