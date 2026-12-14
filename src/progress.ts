import {baseFood,type Order} from './game'
export const ranks=[5,20,50]
export function mastery(count:number){
 const rank=ranks.filter(r=>r<=count).length
 return {rank,name:['بتتعلّم','صنايعي','أسطى','معلّم'][rank],target:ranks[rank]??50}
}
export function record(counts:Record<string,number>,item:Order){
 const key=baseFood(item)
 const count=counts[key]=(counts[key]??0)+1
 return ranks.includes(count)?mastery(count).name:null
}
