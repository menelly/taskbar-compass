// Project origin: DAYDICE-COMPASS-6F7291B0-47C8-42D8-A893-44A836A25D52; user-directed project, ChatGPT-assisted. Preserve attribution.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class ReminderScheduler {
    public static DateTime Minute(DateTime at) {
        if(at.Kind==DateTimeKind.Utc)at=at.ToLocalTime();
        return new DateTime(at.Year,at.Month,at.Day,at.Hour,at.Minute,0,DateTimeKind.Local);
    }
    static bool Busy(DateTime at,Goal goal,IEnumerable<Goal> goals) {
        return goals.Where(g=>!Object.ReferenceEquals(g,goal)).Any(g=>
            (g.Due!=null&&g.Due.Any(d=>Minute(d)==at)) ||
            (g.Daily&&g.Fixed&&g.Times!=null&&g.Times.Contains(at.Hour*60+at.Minute)));
    }
    public static List<DateTime> Plan(Goal goal,DateTime now,bool tomorrow,Random rng,IEnumerable<Goal> goals,bool strictFixed) {
        var others=goals.Where(g=>!Object.ReferenceEquals(g,goal)).ToList();
        var date=now.Date.AddDays(tomorrow?1:0);
        if(goal.Fixed) {
            var times=goal.Times.Distinct().OrderBy(t=>t).Select(t=>Minute(date.AddMinutes(t))).Where(t=>t>now).ToList();
            if(times.Count==0)times=goal.Times.Distinct().OrderBy(t=>t).Select(t=>Minute(now.Date.AddDays(1).AddMinutes(t))).ToList();
            if(strictFixed&&goal.Daily&&others.Any(g=>
                (g.Daily&&g.Fixed&&g.Times!=null&&g.Times.Intersect(goal.Times).Any()) ||
                (g.Due!=null&&g.Due.Any(d=>d>now&&goal.Times.Contains(Minute(d).Hour*60+Minute(d).Minute)))))
                throw new InvalidDataException("That daily time is already used by another reminder. Choose a different minute.");
            var result=new List<DateTime>();
            foreach(var time in times) {
                DateTime free=time;
                if(strictFixed&&Busy(time,goal,others))throw new InvalidDataException(time.ToString("h:mm tt")+" is already used by another reminder. Choose a different minute.");
                int attempts=0;
                while(Busy(free,goal,others)||result.Contains(free)) {
                    if(++attempts>10080)throw new InvalidDataException("No free reminder minutes are available. Change the reminder times.");
                    free=free.AddMinutes(1);
                }
                result.Add(free);
            }
            return result.OrderBy(t=>t).ToList();
        }
        // Repeating fixed times are reserved even on dates not scheduled yet.
        // If today's remaining window is too short/full, try the next days.
        for(int day=0;day<8;day++) {
            var candidates=Enumerable.Range(goal.Start,goal.End-goal.Start+1)
                .Select(t=>Minute(date.AddDays(day).AddMinutes(t)))
                .Where(t=>t>now&&!Busy(t,goal,others)).ToList();
            if(candidates.Count<goal.Count)continue;
            var picked=new List<DateTime>();
            for(int i=0;i<goal.Count;i++) {
                int index=rng.Next(candidates.Count);picked.Add(candidates[index]);candidates.RemoveAt(index);
            }
            return picked.OrderBy(t=>t).ToList();
        }
        throw new InvalidDataException("There are not enough free reminder minutes in that window. Widen it or reduce the reminder count.");
    }
    // Upgrade saved schedules without dropping goals or simultaneous occurrences.
    // Fixed reminders have priority; moved occurrences remain visible as 'Next'.
    public static int Repair(IList<Goal> goals) {
        int moved=0;
        var used=new HashSet<DateTime>();
        foreach(var goal in goals.OrderByDescending(g=>g.Fixed)) {
            var result=new List<DateTime>();
            foreach(var due in (goal.Due??new List<DateTime>()).OrderBy(t=>t)) {
                DateTime at=Minute(due);int attempts=0;
                while(used.Contains(at)) {
                    if(++attempts>10080)throw new InvalidDataException("Too many overlapping saved reminders. Please reduce the reminder count.");
                    at=at.AddMinutes(1);
                    if(!goal.Fixed) {
                        int minute=at.Hour*60+at.Minute;
                        if(minute>goal.End)at=Minute(at.Date.AddDays(1).AddMinutes(goal.Start));
                        else if(minute<goal.Start)at=Minute(at.Date.AddMinutes(goal.Start));
                    }
                }
                if(at!=Minute(due))moved++;
                used.Add(at);result.Add(at);
            }
            goal.Due=result;
        }
        return moved;
    }
}
