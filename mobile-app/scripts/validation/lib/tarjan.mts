export function stronglyConnectedComponents(graph: Map<string, Set<string>>): string[][] {
  const indexByNode = new Map<string, number>();
  const lowLink = new Map<string, number>();
  const stack: string[] = [];
  const onStack = new Set<string>();
  const components: string[][] = [];
  let nextIndex = 0;

  const nodes = [...graph.keys()].sort();

  function visit(node: string): void {
    indexByNode.set(node, nextIndex);
    lowLink.set(node, nextIndex);
    nextIndex += 1;
    stack.push(node);
    onStack.add(node);

    const neighbors = [...(graph.get(node) ?? [])].sort();
    for (const neighbor of neighbors) {
      if (!indexByNode.has(neighbor)) {
        visit(neighbor);
        lowLink.set(node, Math.min(lowLink.get(node)!, lowLink.get(neighbor)!));
      } else if (onStack.has(neighbor)) {
        lowLink.set(node, Math.min(lowLink.get(node)!, indexByNode.get(neighbor)!));
      }
    }

    if (lowLink.get(node) === indexByNode.get(node)) {
      const component: string[] = [];
      let current = "";
      do {
        current = stack.pop()!;
        onStack.delete(current);
        component.push(current);
      } while (current !== node);
      component.sort();
      if (component.length > 1 || (graph.get(node)?.has(node) ?? false)) {
        components.push(component);
      }
    }
  }

  for (const node of nodes) {
    if (!indexByNode.has(node)) {
      visit(node);
    }
  }

  return components.sort((left, right) => left[0].localeCompare(right[0]));
}
