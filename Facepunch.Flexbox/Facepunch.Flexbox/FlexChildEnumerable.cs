using System;
using System.Collections;
using System.Collections.Generic;

namespace Facepunch.Flexbox;

internal struct FlexChildEnumerable(FlexElementBase parent, bool reversed) : IEnumerable<IFlexNode>, IEnumerable
{
	private readonly FlexElementBase _parent = parent;

	private readonly bool _reversed = reversed;

	public FlexChildEnumerator GetEnumerator()
	{
		return new FlexChildEnumerator(_parent, _reversed);
	}

	IEnumerator<IFlexNode> IEnumerable<IFlexNode>.GetEnumerator()
	{
		throw new NotSupportedException();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		throw new NotSupportedException();
	}
}
