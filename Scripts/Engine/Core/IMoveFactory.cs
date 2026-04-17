using System.Collections.Generic;

// Knows how to construct one IMove primitive from a property bag. The bag
// will normally come from YAML in Phase 3 (e.g. {"distance": 8}) but the
// factory deliberately doesn't know about its source so it can be driven by
// any data format.
public interface IMoveFactory {
	string Name { get; }
	IMove Create (IReadOnlyDictionary<string, object> properties);
}
