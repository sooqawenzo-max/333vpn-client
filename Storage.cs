using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace Three {
internal sealed class FutureProfile:Exception {}
internal sealed partial class Panel333 {
    // Only the UI thread owns the live document. At most one snapshot is on disk
    // or being written. Import, forget and exit drain older writes before continuing.
    double saveAt=Double.PositiveInfinity;
    Task<string> writing;
    void Save(){
        if(!sample)saveAt=Now+.23;
    }
    void Persist(bool drain){
        if(sample)return;
        while(true){
            if(writing!=null){
                if(!drain&&!writing.IsCompleted)return;
                string failure=writing.GetAwaiter().GetResult();writing=null;
                if(failure!=""&&!IsDisposed&&!Disposing&&!closing)Notify(failure);
            }
            if(Double.IsPositiveInfinity(saveAt)||!drain&&Now<saveAt)return;
            saveAt=Double.PositiveInfinity;
            var snapshot=book.Snapshot();
            writing=Task.Run(()=>{
                try{storage.Save(snapshot);return "";}
                catch(FutureProfile){return "Профиль создан в новой версии. Обнови 333.";}
                catch(Problem){return "Не удалось сохранить профиль. Проверь подписку.";}
                catch(Exception){return "Изменения не сохранены. Проверь доступ к папке 333.";}
            });
        }
    }
}
internal sealed class Store {
    readonly string directory;
    internal readonly string Current,Backup;
    internal bool Recovered {get;private set;}
    internal bool Unreadable {get;private set;}
    internal bool Newer {get;private set;}
    const int MaxSize=12*1024*1024;
    internal Store(string root){
        directory=Path.GetFullPath(root);
        Current=Path.Combine(directory,"profile.bin");
        Backup=Path.Combine(directory,"profile.bak");
    }
    static Book Read(string path){
        if(new FileInfo(path).Length>MaxSize)throw new Problem("Профиль слишком большой.");
        return Profile.ReadBook(Profile.Unprotect(File.ReadAllBytes(path)));
    }
    internal Book Load(){
        Unreadable=Newer=Recovered=false;
        if(!File.Exists(Current)&&!File.Exists(Backup))return new Book();
        try{
            if(File.Exists(Current)){
                try{return Read(Current);}
                catch(FutureProfile){throw;}
                catch(Exception){if(!File.Exists(Backup))throw;}
            }
            var b=Read(Backup);Recovered=true;return b;
        }catch(FutureProfile){Newer=true;throw;}
        catch{Unreadable=true;throw;}
    }
    // A corrupt copy is never rotated over the last intact backup. Forgetting a
    // subscription removes both copies, while a normal update keeps one generation.
    internal void Save(Book value,bool replaceUnreadable=false){
        if(Newer)throw new FutureProfile();
        if(Unreadable&&!replaceUnreadable)throw new Problem("Нужно восстановить подписку.");
        value.Schema=1;
        var json=Profile.Json().Serialize(value);
        Profile.ReadBook(json);
        var payload=Profile.Protect(json);
        if(payload.Length>MaxSize)throw new Problem("Профиль слишком большой.");
        Directory.CreateDirectory(directory);
        string tmp=Current+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var temp=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                temp.Write(payload,0,payload.Length);temp.Flush(true);
            }
            bool erase=value.Nodes.Count==0;
            if((erase||Unreadable)&&File.Exists(Backup))File.Delete(Backup);
            if(File.Exists(Current)){
                bool keep=!erase&&!Recovered&&!Unreadable;
                if(keep){
                    try{Read(Current);}
                    catch(FutureProfile){Newer=true;throw;}
                    catch(CryptographicException){keep=false;}
                    catch(Problem){keep=false;}
                    catch(ArgumentException){keep=false;}
                    catch(InvalidOperationException){keep=false;}
                }
                File.Replace(tmp,Current,keep?Backup:null);
            }else File.Move(tmp,Current);
            Recovered=false;Unreadable=false;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
}
