import { WORKSPACES_KEY } from "../constans/workspaces_key";
import { Workspace } from "../types/workspace";

export function saveWorkspaces(workspaces: Workspace[]) {
  window.localStorage.setItem(WORKSPACES_KEY, JSON.stringify(workspaces))
}

