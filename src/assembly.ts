import type {Station} from './game'

// Everything is local to the destination plate. No timers delay game input.
export function assemble(target:HTMLElement,key:Station){
  target.querySelector('.assembly')?.remove()
  if(matchMedia('(prefers-reduced-motion: reduce)').matches)return
  const layer=document.createElement('div')
  layer.className='assembly '+key
  layer.setAttribute('aria-hidden','true')
  target.append(layer)
  const sauce=key==='chili'||key==='tahini'
  if(sauce){
    layer.innerHTML='<img src="/art/'+key+'.webp"><i></i>'
    target.dataset.lastSauce=key
  }else if(key==='foul'){
    layer.innerHTML='<img src="/art/ladle.webp">'+ '<i></i>'.repeat(5)
  }else{
    const count=key==='fries'?6:key==='falafel'?3:1
    layer.innerHTML='<i></i>'.repeat(count)
    for(const [i,piece] of Array.from(layer.children).entries()){
      const x=(i-(count-1)/2)*(key==='fries'?8:15)
      piece.animate([
        {transform:'translate(0,-145%) rotate(-23deg)',opacity:0},
        {transform:'translate('+x+'%,-103%) rotate(-6deg)',opacity:1,offset:.29},
        {transform:'translate('+x*2.5+'%,0) rotate('+(-17+i*6)+'deg)',opacity:1,offset:.77},
        {transform:'translate('+x*2.5+'%,16%)',opacity:0}
      ],{duration:290,delay:i*21,fill:'both'})
    }
  }
  setTimeout(()=>layer.remove(),550)
}
