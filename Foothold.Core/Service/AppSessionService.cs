using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Foothold.Core.Service {

  public interface IAppSessionService {
    string NameOnSession { get; }
    string Provider { get; }
    int OrganizationId { get; }
    int MachineId { get; }
    int SessionId { get; }    
    void Initialize(string nameOnSession, int orgId, int machineId, int sessionId, string provider);
    string GetHumanHarnessKey();
    string GetHumanOperatorKey();
    string GetHumanTodoKey();
  }

  public class AppSessionService : IAppSessionService {
    public string NameOnSession { get; private set; } = "";
    public int OrganizationId { get; private set; } = 0;
    public int MachineId { get; private set; } = 0;
    public int SessionId { get; private set; } = 0;
    public string Provider { get; private set; } = "";

    public void Initialize(string nameOnSession, int orgId, int machineId, int sessionId, string provider) {
      NameOnSession = nameOnSession;
      OrganizationId = orgId;
      MachineId = machineId;
      SessionId = sessionId;
      Provider = provider;
    }

    public string GetHumanHarnessKey() {
      return $"{MachineId}-HumanUserPresence";
    }
    public string GetHumanOperatorKey() {
      return $"{MachineId}-HumanUserOperator";
    }
    public string GetHumanTodoKey() { 
      return $"{MachineId}-HumanUserTodo";
    }
  }

}
