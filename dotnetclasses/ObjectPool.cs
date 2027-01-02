using System;
using System.Collections.Generic;
using System.Linq;

public class Obj<T>
{
	public int id;
	public T instance; 
}

public class ObjectPool<T>
{
	public List<Obj<T>> objects;
	public int currId;
	public int capacity;
	public Action<T, float> processInstance;

	public ObjectPool(int capacity, Action<T, float> processInstance)
	{
		this.capacity = capacity;
		objects = new List<Obj<T>>(capacity);
		this.processInstance = processInstance;
	}

	public bool isFull()
	{
		return objects.Count >= capacity;
	}

	public int getNextId()
	{
		return currId;
	}

	public int addInstance(T instance)
	{
		var id = currId;
		objects.Add(new Obj<T>
		{
			id = id,
			instance = instance
		});
		currId += 1;
		return id;
	}

	public T getById(int id)
	{
		var obj = objects.FirstOrDefault((x) => x.id == id); 
		if (obj == null)
		{
			return default(T);
		}
		return obj.instance;
	}
	public T getByFilter(Func<T, bool> filter)
	{
		var obj = objects.FirstOrDefault((x) => filter(x.instance)); 
		if (obj == null)
		{
			return default(T);
		}
		return obj.instance;
	}

	public void process(float delta)
	{
		foreach (var obj in objects)
		{
			processInstance(obj.instance, delta);
		}
	}
}