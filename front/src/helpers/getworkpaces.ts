import { WORKSPACES_KEY } from "../constans/workspaces_key";
import { Workspace } from "../types/workspace";
import { readStorage } from "./readstorages";

export function getWorkspaces() {
  return readStorage<Workspace[]>(WORKSPACES_KEY, [])
}
