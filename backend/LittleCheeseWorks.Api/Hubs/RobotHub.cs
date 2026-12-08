using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LittleCheeseWorks.Api.Hubs;

// Canal en tiempo real (SignalR) en /hubs/robots.
// La app o el tablero de la feria llaman a Seguir(robotId) y desde ese momento
// reciben el evento "telemetria" cada vez que ese robot manda una lectura,
// y "alerta" cuando el robot avisa una falla. Pide el mismo token JWT que la API.
[Authorize]
public class RobotHub : Hub
{
    public static string Grupo(int robotId) => $"robot-{robotId}";

    public Task Seguir(int robotId) => Groups.AddToGroupAsync(Context.ConnectionId, Grupo(robotId));

    public Task DejarDeSeguir(int robotId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupo(robotId));
}
