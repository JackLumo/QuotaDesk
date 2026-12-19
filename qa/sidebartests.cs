using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace QuotaDesk {
internal static partial class SessionIndex {
    static void CheckPinChanges(Action<bool,string> verify,string original,string[] homes,string cli,string[] ids,string file){
        string target=homes[1],source=homes[0];
        Func<string,Bridge> open=profile=>new Bridge(cli,profile,CancellationToken.None,HomeMode.History,original);
        Action<int> newest=i=>WithIndex(original,true,db=>Sql(db,
            "UPDATE threads SET recency_at_ms=CASE WHEN id=?1 THEN 2000000000000 ELSE 1900000000000 END",null,ids[i]));
        Func<string,HistoryCheck> swap=home=>Prepare(home,original,homes,cli,BeforeSwitch(original),new SidebarSettings(file));
        SharedHistory.Ensure(source,original);
        newest(0);
        var result=swap(source);
        verify(result.Sidebar==SidebarResult.Pinned&&result.Before==ids[0]&&!result.SidebarFiltered,
            "next switch follows activity on an older desktop task");
        SharedHistory.Detach(target,original);
        using(var client=open(source)){
            CheckSidebarAfterStart(original,result);
            verify(result.Sidebar==SidebarResult.Pinned,"post-launch confirmation agrees with the restarted index");
            verify(FirstPinned(client)==ids[0]&&PlacementOf(original,ids[1]).Section=="","only the most recent managed task stays pinned");
            client.Call("thread/section/move",new{threadId=ids[0],sectionId=(string)null},3);
            CheckSidebarAfterStart(original,result);
            verify(result.Sidebar==SidebarResult.Unconfirmed,"post-launch check never claims a placement that has disappeared");
        }
        verify(swap(source).Sidebar==SidebarResult.Unpinned&&PlacementOf(original,ids[0]).Section=="",
            "a manual unpin remains in effect when switching again");
        using(var client=open(source)){
            client.Call("thread/section/move",new{threadId=ids[0],sectionId=PinnedSection},3);
        }
        var personal=PlacementOf(original,ids[0]).Stamp;
        newest(1);
        SharedHistory.Ensure(target,original);
        verify(swap(target).Sidebar==SidebarResult.Pinned,"switch after a manual re-pin succeeds");
        using(var client=open(target)){
            verify(FirstPinned(client)==ids[1]&&PlacementOf(original,ids[0]).Stamp==personal,
                "newest task comes before manual pins without rewriting them");
        }
        var opt=new SidebarSettings(file);
        opt.Change(false,opt.Saved);
        verify(swap(source).Sidebar==SidebarResult.Off&&PlacementOf(original,ids[0]).Stamp==personal&&
            PlacementOf(original,ids[1]).Section==""&&new SidebarSettings(file).Saved==null,
            "opt-out releases only the unchanged auto pin on next switch");
        opt.Change(true,null);
        string section;
        using(var client=open(source)){
            section=Json.Str(Json.Obj(client.Call("threadSection/create",new{name="Fixture"},3),"section"),"id");
            client.Call("thread/section/move",new{threadId=ids[1],sectionId=section},3);
        }
        verify(swap(target).Sidebar==SidebarResult.Grouped&&section!=""&&PlacementOf(original,ids[1]).Section==section,
            "custom section members stay in their chosen group");
        newest(0);
        verify(swap(source).Sidebar==SidebarResult.Pinned&&new SidebarSettings(file).Saved==null&&
            PlacementOf(original,ids[0]).Stamp==personal,"pre-existing manual pins are never claimed by the manager");
        using(var client=open(source)){
            client.Call("thread/section/move",new{threadId=ids[0],sectionId=(string)null},3);
            client.Call("thread/section/move",new{threadId=ids[1],sectionId=(string)null},3);
        }
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET source='cli' WHERE id=?1",null,ids[0]));
        verify(BeforeSwitch(original)==ids[1],"newer terminal tasks do not displace desktop tasks");
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET source='vscode' WHERE id=?1",null,ids[0]));
        WithIndex(original,true,db=>Transaction(db,()=>{
            Sql(db,"UPDATE threads SET preview='', first_user_message='' WHERE id=?1",null,ids[0]);
        }));
        verify(BeforeSwitch(original)==ids[1],"empty desktop drafts do not displace a saved user task");
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET preview='test 0',first_user_message='test 0' WHERE id=?1",null,ids[0]));
        var broken=new SidebarSettings(Path.Combine(file,"bad.txt"));
        var failed=Prepare(target,original,homes,cli,ids[0],broken);
        verify(failed.Verified&&failed.Sidebar==SidebarResult.Unconfirmed&&PlacementOf(original,ids[0]).Section=="",
            "a failed settings write rolls back the new pin without invalidating index checks");
        var epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
        long past=(long)(DateTime.UtcNow.AddMinutes(-20)-epoch).TotalMilliseconds;
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET recency_at_ms=?1",null,past.ToString()));
        var before=BeforeSwitch(original);
        var late=Guid.NewGuid().ToString();
        string fixture=Recent(original,false,2).Single(t=>t.Id==ids[0]).Path;
        string lateFile=fixture.Replace(ids[0],late);
        string bytes=File.ReadAllText(fixture).Replace(ids[0],late);
        File.WriteAllText(lateFile,bytes);
        verify(Absent(original,new[]{late}).Count==1&&before!=late,"final desktop task is on disk but missing from the pre-close snapshot");
        var recovered=Prepare(target,original,homes,cli,before,new SidebarSettings(file));
        verify(recovered.Verified&&recovered.Recovered>0&&recovered.Before==late&&recovered.Sidebar==SidebarResult.Pinned,
            "first switch pins a newly flushed task even when the old snapshot chose another");
        using(var client=open(target))
            verify(FirstPinned(client)==late&&File.ReadAllText(lateFile)==bytes,"restarted native list keeps the delayed task and leaves its file intact");
    }
}
}
