using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class ReminderTests {
    static readonly DateTime Now=new DateTime(2026,12,11,12,0,0);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static Goal Fixed(int minute,bool daily){return new Goal{Title="Fixed",Fixed=true,Daily=daily,Times=new[]{minute},Due=new List<DateTime>{Now.Date.AddMinutes(minute)}};}
    static Goal RandomGoal(int count){return new Goal{Title="Random",Start=780,End=782,Count=count,Due=new List<DateTime>()};}
    static void Reject(Action action,string message){try{action();}catch(InvalidDataException){return;}throw new Exception(message);}
    public static void Run(){
        var fixedGoal=Fixed(780,true);
        for(int seed=0;seed<100;seed++) {
            var random=RandomGoal(2);
            var planned=ReminderScheduler.Plan(random,Now,false,new Random(seed),new[]{fixedGoal},true);
            Check(planned.Count==2&&planned.Distinct().Count()==2&&!planned.Contains(fixedGoal.Due[0]),"Random slots collide with fixed times");
            random.Due=planned;
            var next=RandomGoal(1);
            var second=ReminderScheduler.Plan(next,Now,false,new Random(seed),new[]{fixedGoal,random},true);
            Check(second.Count==1&&second[0].Date>Now.Date,"A full day must roll forward, not reuse a taken slot");
        }
        var occupied=RandomGoal(1);occupied.Due.Add(Now.Date.AddHours(13));
        Reject(()=>ReminderScheduler.Plan(Fixed(780,false),Now,false,new Random(1),new[]{occupied},true),"Fixed collision accepted");
        Reject(()=>ReminderScheduler.Plan(Fixed(780,true),Now,false,new Random(1),new[]{fixedGoal},true),"Daily fixed collision accepted");
        fixedGoal.Due=new List<DateTime>{Now.Date.AddDays(4).AddHours(13)};
        var reserved=ReminderScheduler.Plan(RandomGoal(2),Now,false,new Random(1),new[]{fixedGoal},true);
        Check(reserved.All(t=>t.Hour*60+t.Minute!=780),"Future recurring fixed slot was not reserved");
        var full=RandomGoal(1);full.Start=full.End=780;
        Reject(()=>ReminderScheduler.Plan(full,Now,false,new Random(1),new[]{fixedGoal},true),"Permanent exhausted window accepted");
        var three=RandomGoal(3);
        var late=ReminderScheduler.Plan(three,Now.Date.AddHours(13).AddMinutes(1.5),false,new Random(1),new Goal[0],true);
        Check(late.Count==3&&late.All(t=>t.Date==Now.Date.AddDays(1)),"Partial schedule silently dropped reminders");
        var renewal=ReminderScheduler.Plan(Fixed(780,true),Now,false,new Random(1),new[]{fixedGoal},false);
        Check(renewal.Single().Minute==1,"Legacy daily fixed collision not staggered");
        var a=Fixed(780,false);var b=RandomGoal(1);var c=RandomGoal(1);
        b.Due.Add(Now.Date.AddHours(13));c.Due.Add(Now.Date.AddHours(13));
        var goals=new[]{a,b,c};
        Check(ReminderScheduler.Repair(goals)==2,"Saved overlap repair count wrong");
        var all=goals.SelectMany(g=>g.Due).ToList();
        Check(all.Count==3&&all.Distinct().Count()==3&&a.Due[0].Hour==13&&a.Due[0].Minute==0,"Repair lost or duplicated reminders");
        Check(ReminderScheduler.Repair(goals)==0,"Repair must be stable across reloads");
        var shifted=ReminderScheduler.Plan(RandomGoal(1),Now,true,new Random(2),new Goal[0],true);
        Check(shifted.Single().Date==Now.Date.AddDays(1),"Daily renewal must use tomorrow");
    }
}
