using System;
using TE2_Qol;
class Program
{
 static int count;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
 static void Main()
 {
  var host=new PauseState();host.Reset(7,false);var guest=new PauseState();guest.Reset(7,true);
  Check(!guest.Set(true),"guest cannot author state");Check(guest.Accept(host.Encode())&&!guest.Paused,"initial state");
  host.Set(true);string paused=host.Encode();Check(guest.Accept(paused)&&guest.Paused,"host pause accepted");
  host.Set(false);Check(guest.Accept(host.Encode())&&!guest.Paused,"resume accepted");Check(!guest.Accept(paused)&&!guest.Paused,"stale pause ignored");
  foreach(var value in new[]{null,"","7|bad|1|1","9|"+Guid.NewGuid().ToString("N")+"|2|1","7|"+Guid.Empty+"|2|1","7|"+Guid.NewGuid()+"|-1|1","7|"+Guid.NewGuid()+"|2|yes"})
   Check(!guest.Accept(value),"malformed or wrong authority rejected");
  guest.Reset(8,false);Check(!guest.Paused&&!guest.Guest,"new master resets transient pause");
  Console.WriteLine("PASS "+count+" pause state checks");
 }
}
