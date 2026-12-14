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

export const challenges=[
 {name:'فطار الحارة',goal:35,unit:'زبون',prize:'النيل'},
 {name:'إيدك سريعة',goal:15,unit:'طلب سريع',prize:'الورد'},
 {name:'وردية مظبوطة',goal:3,unit:'أيام كاملة من غير حرق',prize:'الفيروز'},
 {name:'نجم الأسبوع',goal:9,unit:'نجوم في مراحل كسبتها',prize:'الشمس'}
]
export function weekIndex(now:Date){
 // Egyptian week starts on Saturday. Using calendar dates avoids DST drift.
 return Math.floor((Date.UTC(now.getFullYear(),now.getMonth(),now.getDate())-Date.UTC(2025,0,4))/604800000)
}
export function weeklyState(save:{week:number;weeklyCount:number;prizes:number},now:Date,amount=0){
 const week=weekIndex(now)
 const id=((week%4)+4)%4
 const challenge=challenges[id]
 const before=save.week===week?save.weeklyCount:0
 const count=Math.min(challenge.goal,before+amount)
 const earned=count===challenge.goal&&before<count
 return {...challenge,count,id,earned,week,prizes:save.prizes|(earned?1<<id:0)}
}
