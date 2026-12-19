using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal enum SidebarResult { Off,Empty,Pinned,Grouped,Project,Unpinned,Unconfirmed }

internal sealed class SidebarSettings {
    readonly string path;
    internal bool Enabled {get;private set;}
    internal bool Readable {get;private set;}
    internal string Saved {get;private set;}
    internal SidebarSettings(string file){
        path=file;
        try{
            if(!String.IsNullOrEmpty(file)&&File.Exists(file)){
                var info=new FileInfo(file);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length>160)return;
                var fields=File.ReadAllText(file).Trim().Split(' ');
                if(fields[0]!="on"&&fields[0]!="off")return;
                if(fields.Length!=1){
                    Guid id;long time,position;
                    if(fields.Length!=4||!Guid.TryParseExact(fields[1],"D",out id)||
                       !Int64.TryParse(fields[2],NumberStyles.None,CultureInfo.InvariantCulture,out time)||time<=0||
                       !Int64.TryParse(fields[3],NumberStyles.Integer,CultureInfo.InvariantCulture,out position))return;
                    Saved=String.Join(" ",fields,1,3);
                }
                Enabled=fields[0]=="on";
            }else Enabled=true;
            Readable=true;
        }catch{Readable=false;Enabled=false;}
    }
    internal void Change(bool enabled,string saved){
        if(!Readable)throw new IOException();
        Desk.WritePreference(path,(enabled?"on":"off")+(saved==null?"":" "+saved));
        Enabled=enabled;
        Saved=saved;
    }
}

internal static partial class SessionIndex {
    // Codex 内置分组的稳定 ID。调用前还需在本机分组列表中核实，不能用同名自建分组替代。
    const string PinnedSection="01984de2-8f74-7c91-a3b2-5c5e937cf318";
    sealed class Placement {
        internal string Id,Section,Entered,Position,Project;
        internal string Stamp {
            get{return Section==PinnedSection&&Entered!=""&&Position!=""?Id+" "+Entered+" "+Position:null;}
        }
    }
    static Placement PlacementOf(string root,string id){
        Placement found=null;
        WithIndex(root,false,db=>{
            var cols=Columns(db);
            string project=cols.Contains("project_id")?"project_id":"NULL";
            Sql(db,"SELECT thread_section_id,section_entered_at_ms,section_position,"+project+" FROM threads WHERE "+
                UserRows(cols)+" AND source='vscode' AND id=?1 AND COALESCE(is_pinned,0)=0",s=>{
                    found=new Placement{Id=id,Section=Text(s,0),Entered=Text(s,1),Position=Text(s,2),Project=Text(s,3)};
                },id);
        });
        return found;
    }
    static bool HasPins(Bridge client){
        var sections=Json.Val(client.Call("threadSection/list",new{limit=100},2),"data") as IList;
        return sections!=null&&sections.Cast<Map>().Any(s=>Json.Str(s,"id")==PinnedSection);
    }
    static string FirstPinned(Bridge client){
        var head=List(client,new{limit=1,archived=false,modelProviders=new string[0],useStateDbOnly=true,
            sectionId=PinnedSection,sortKey="section_position",sortDirection="asc"}).SingleOrDefault();
        if(head==null)return null;
        if(Json.Str(Json.Obj(head,"section"),"id")!=PinnedSection)throw new IOException();
        return Json.Str(head,"id");
    }
    static bool InSection(Bridge client,Placement item){
        var match=List(client,new{archived=false,limit=1,modelProviders=new string[0],useStateDbOnly=true,
            sectionId=item.Section,sortKey="section_position",sortDirection="asc",includedThreadIds=new[]{item.Id}}).SingleOrDefault();
        return Json.Str(match,"id")==item.Id&&Json.Str(Json.Obj(match,"section"),"id")==item.Section;
    }
    static void ReleasePin(Bridge client,string original,string saved){
        if(saved==null)return;
        var id=saved.Split(' ')[0];
        var placed=PlacementOf(original,id);
        if(placed==null||placed.Stamp!=saved)return;
        client.Call("thread/section/move",new{threadId=id,sectionId=(string)null},2);
        var check=PlacementOf(original,id);
        if(check==null||check.Section!="")throw new IOException();
    }
    internal static void CheckSidebarAfterStart(string original,HistoryCheck report){
        if(report.Sidebar!=SidebarResult.Pinned&&report.Sidebar!=SidebarResult.Grouped&&report.Sidebar!=SidebarResult.Project)return;
        for(int pass=0;pass<2;pass++){
            try{
                var item=PlacementOf(original,report.SidebarThread??report.Before);
                bool projectOk=String.IsNullOrEmpty(report.LatestProject)||
                    (PlacementOf(original,report.Before)??new Placement()).Project==report.LatestProject;
                if(projectOk&&item!=null&&(report.Sidebar==SidebarResult.Project?item.Project==report.LatestProject:
                    item.Project==""&&item.Section==report.SidebarSection))return;
            }catch{}
            if(pass==0)System.Threading.Thread.Sleep(160);
        }
        report.Sidebar=SidebarResult.Unconfirmed;
    }
    static HashSet<string> ProjectTasks(string source,string target){
        var protectedIds=new HashSet<string>();
        foreach(var home in new[]{source,target}.Where(s=>!String.IsNullOrEmpty(s)).Distinct(StringComparer.OrdinalIgnoreCase))
            ProjectStore(home,settings=>{
                protectedIds.UnionWith(settings.Object(Memberships).Keys);
                protectedIds.UnionWith(settings.OtherAssignments);
            });
        return protectedIds;
    }
    static void UpdateSidebar(Bridge client,string original,HistoryCheck report,SidebarSettings settings,string sourceHome){
        try{
            if(!settings.Readable)throw new IOException();
            if(!settings.Enabled&&settings.Saved==null)return;
            var latest=settings.Enabled?Recent(original,false,1,true).SingleOrDefault():null;
            var task=latest;
            if(latest==null&&settings.Enabled&&(report.Before!=null||report.Missing.Count>0))return;
            if(latest!=null){
                if(latest.Empty||latest.Modified<=0||report.Missing.Contains(latest.Id)||!CanOpen(original,report.Home,latest))return;
                report.Before=latest.Id;
                report.LatestProject=latest.Project;
                report.SidebarFiltered=report.Filtered.Contains(latest.Id);
                var assigned=ProjectTasks(sourceHome,report.Home);
                if(latest.Project!=""||assigned.Contains(latest.Id)){
                    task=Recent(original,false,64,true,true).FirstOrDefault(t=>!assigned.Contains(t.Id));
                    if(task!=null&&(task.Empty||task.Modified<=0||report.Missing.Contains(task.Id)||
                        !CanOpen(original,report.Home,task)||!Indexed(client,new[]{task.Id},false).Contains(task.Id)))return;
                }
                if(task!=null){
                    report.SidebarThread=task.Id;
                    report.SidebarFiltered|=report.Filtered.Contains(task.Id);
                }
            }
            if(latest==null&&settings.Saved==null){report.Sidebar=SidebarResult.Empty;return;}
            if(!HasPins(client))throw new IOException();
            string saved=settings.Saved;
            bool same=task!=null&&saved!=null&&saved.StartsWith(task.Id+" ",StringComparison.Ordinal);
            if(saved!=null&&!same){
                ReleasePin(client,original,saved);
                settings.Change(settings.Enabled,null);
            }
            if(task==null){
                report.Sidebar=!settings.Enabled?SidebarResult.Off:latest==null?SidebarResult.Empty:
                    latest.Project!=""?SidebarResult.Project:SidebarResult.Unconfirmed;
                return;
            }
            var current=PlacementOf(original,task.Id);
            if(current==null||current.Project!="")return;
            if(current.Section!=""){
                if(InSection(client,current)){
                    report.SidebarSection=current.Section;
                    report.Sidebar=current.Section==PinnedSection?SidebarResult.Pinned:SidebarResult.Grouped;
                }
                return;
            }
            if(same){report.Sidebar=SidebarResult.Unpinned;return;}
            var first=FirstPinned(client);
            var pending=PlacementOf(original,task.Id);
            if(pending==null||pending.Section!=""||pending.Project!=""||BeforeSwitch(original)!=latest.Id)return;
            client.Call("thread/section/move",new{threadId=task.Id,sectionId=PinnedSection,beforeThreadId=first},2);
            var pinned=PlacementOf(original,task.Id);
            if(pinned==null||pinned.Stamp==null)return;
            try{settings.Change(true,pinned.Stamp);}
            catch{ReleasePin(client,original,pinned.Stamp);throw;}
            if(FirstPinned(client)==task.Id){
                report.SidebarSection=PinnedSection;
                report.Sidebar=SidebarResult.Pinned;
            }
        }catch{report.Sidebar=SidebarResult.Unconfirmed;}
    }
}
}
