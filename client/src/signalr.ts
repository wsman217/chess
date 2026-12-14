import { HubConnection, HubConnectionBuilder } from "@microsoft/signalr";
import type { GameDto, ResultDto } from "./types";

export interface GameHandlers {
  onUpdated: (dto: GameDto) => void;
  onOpponentJoined: (dto: GameDto) => void;
  onOpponentLeft: () => void;
  onDrawOffered: (by: string) => void;
  onEnded: (result: ResultDto) => void;
  onError: (message: string) => void;
  onClosed: () => void;
}

export function createConnection(handlers: GameHandlers): HubConnection {
  const connection = new HubConnectionBuilder().withUrl("/hubs/game").build();
  connection.on("GameUpdated", handlers.onUpdated);
  connection.on("OpponentJoined", handlers.onOpponentJoined);
  connection.on("OpponentLeft", handlers.onOpponentLeft);
  connection.on("DrawOffered", handlers.onDrawOffered);
  connection.on("GameEnded", handlers.onEnded);
  connection.on("Error", handlers.onError);
  connection.onclose(() => handlers.onClosed());
  return connection;
}
