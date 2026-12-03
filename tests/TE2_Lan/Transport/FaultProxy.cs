using System.Net;
using System.Net.Sockets;

// Loopback-only fault injector. Exercises the real Photon UDP implementation, not protocol stubs.
sealed class FaultProxy:IDisposable
{
 readonly UdpClient socket=new(new IPEndPoint(IPAddress.Loopback,0));readonly IPEndPoint server;
 readonly Thread worker;volatile bool running=true;IPEndPoint client;
 public volatile bool DropClientData,DuplicateClientData,HoldClientData,DropServerFragment;
 public volatile bool DropClientAcks;
 public volatile int DropServerEvent=-1;
 public byte? DropServerOperation;
 volatile byte[] held;
 public bool HasHeld=>held!=null;
 public string Address=>"127.0.0.1:"+((IPEndPoint)socket.Client.LocalEndPoint).Port;
 public FaultProxy(int serverPort,string serverAddress="127.0.0.1")
 {
  server=new IPEndPoint(IPAddress.Parse(serverAddress),serverPort);socket.Client.ReceiveTimeout=50;
  worker=new Thread(Loop){IsBackground=true};worker.Start();
 }
 void Loop()
 {
  while(running)
  {
   try
   {
    IPEndPoint from=new(IPAddress.Any,0);var bytes=socket.Receive(ref from);
    bool incoming=from.Port==server.Port&&IPAddress.IsLoopback(from.Address);if(!incoming)client=from;if(incoming&&client==null)continue;
    bool data=Has(bytes,type=>type==6||type==8);
    if(incoming)
    {
     if(DropServerFragment&&Has(bytes,type=>type==8)){DropServerFragment=false;continue;}
     if(DropServerEvent>=0&&HasEvent(bytes,(byte)DropServerEvent)){DropServerEvent=-1;continue;}
     if(DropServerOperation.HasValue&&HasMessage(bytes,3,DropServerOperation.Value)){DropServerOperation=null;continue;}
     socket.Send(bytes,bytes.Length,client);
    }
    else
    {
     if(DropClientAcks)
     {
      bytes=WithoutAcks(bytes);if(bytes==null)continue;
     }
     if(data&&DropClientData){DropClientData=false;continue;}
     if(data&&HoldClientData){HoldClientData=false;held=bytes;continue;}
     socket.Send(bytes,bytes.Length,server);
     if(data&&DuplicateClientData){DuplicateClientData=false;socket.Send(bytes,bytes.Length,server);}
     if(data&&held!=null){var release=held;held=null;socket.Send(release,release.Length,server);}
    }
   }
   catch(SocketException){if(!running)return;}
   catch(ObjectDisposedException){return;}
  }
 }
 static byte[] WithoutAcks(byte[] b)
 {
  int header=b[2]==0xCC?16:12,pos=header,count=0;
  var result=new List<byte>(b.Take(header));
  for(int i=0;i<b[3]&&pos+12<=b.Length;i++)
  {int size=Int(b,pos+4);if(size<12||pos+size>b.Length)return null;if(b[pos]!=1){result.AddRange(b.Skip(pos).Take(size));count++;}pos+=size;}
  if(count==0)return null;result[3]=(byte)count;return result.ToArray();
 }
 static int Int(byte[] b,int p)=>(b[p]<<24)|(b[p+1]<<16)|(b[p+2]<<8)|b[p+3];
 static bool Has(byte[] b,Func<byte,bool> type)
 {
  if(b.Length<12)return false;int pos=b[2]==0xCC?16:12;
  for(int i=0;i<b[3]&&pos+12<=b.Length;i++){if(type(b[pos]))return true;int len=Int(b,pos+4);if(len<12)return false;pos+=len;}return false;
 }
 static bool HasEvent(byte[] b,byte code)
 {return HasMessage(b,4,code);}
 static bool HasMessage(byte[] b,byte messageType,byte code)
 {
  if(b.Length<12)return false;int pos=b[2]==0xCC?16:12;
  for(int i=0;i<b[3]&&pos+12<=b.Length;i++)
  {
   int len=Int(b,pos+4);if(len<12)return false;
   if(b[pos]==6&&len>=15&&pos+15<=b.Length&&b[pos+12]==0xF3&&b[pos+13]==messageType&&b[pos+14]==code)return true;
   pos+=len;
  }
  return false;
 }
 public void Dispose(){running=false;socket.Close();worker.Join(500);}
}
