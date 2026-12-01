# Inheritance and Polymorphism in C#

Inheritance lets a class reuse and extend another class: a **derived class** gets the members of its **base class** and can add or replace behaviour. Polymorphism means code that works with a base type can operate on any derived type, with the runtime picking the right implementation. Together they are the backbone of object-oriented design in C# — and also the feature most often overused, so this note covers the mechanics and the limits.

## Base and Derived Classes

```csharp
public class Animal
{
    public string Name { get; set; } = string.Empty;

    public void Sleep() => Console.WriteLine($"{Name} is sleeping.");

    // virtual: derived classes MAY replace this implementation.
    public virtual string Speak() => "...";
}

public class Dog : Animal   // Dog IS-A Animal
{
    public override string Speak() => "Woof!";
}

public class Cat : Animal
{
    public override string Speak() => "Meow!";
}
```

`Dog` inherits `Name` and `Sleep()` from `Animal` and overrides `Speak()`. The colon syntax `class Dog : Animal` declares the IS-A relationship.

## virtual / override vs new (Method Hiding)

This distinction trips up almost everyone. `override` replaces the base implementation for **all** callers, including callers holding a base-type reference. `new` merely **hides** it: the base implementation still runs when the object is viewed through a base reference.

```csharp
public class Base
{
    public virtual string Describe() => "Base";
    public string Identify() => "Base identify";
}

public class OverrideChild : Base
{
    public override string Describe() => "OverrideChild";
}

public class HidingChild : Base
{
    // 'new' hides Base.Identify only when viewed as HidingChild.
    public new string Identify() => "HidingChild identify";
}

Base a = new OverrideChild();
Console.WriteLine(a.Describe());   // "OverrideChild" — override wins through a Base reference.

Base b = new HidingChild();
Console.WriteLine(b.Identify());  // "Base identify" — hiding does NOT apply through a Base reference.

HidingChild c = new HidingChild();
Console.WriteLine(c.Identify());  // "HidingChild identify" — hiding applies through the derived type.
```

Rule of thumb: if you find yourself writing `new`, stop and ask whether the method should have been `virtual` in the base class, or whether the two types should not be in an inheritance relationship at all.

## abstract vs virtual

- `virtual` provides a default implementation that derived classes **may** replace.
- `abstract` provides **no** implementation; derived classes **must** implement it (unless they are also abstract). Only abstract classes can declare abstract members.

```csharp
public abstract class Shape
{
    // Must be implemented by every concrete shape.
    public abstract double Area();

    // Optional to override; has a sensible default.
    public virtual string Describe() => $"A shape with area {Area():F2}";

    // Shared, non-virtual behaviour: same for all shapes.
    public void PrintArea() => Console.WriteLine($"Area: {Area():F2}");
}
```

## sealed override

`sealed` on an override stops further overriding down the chain — useful when a class in the middle of a hierarchy locks in behaviour.

```csharp
public class Vehicle
{
    public virtual void Start() => Console.WriteLine("Vehicle starting");
}

public class Car : Vehicle
{
    public sealed override void Start() => Console.WriteLine("Car starting with key");
}

// SportsCar cannot override Start() again — Car sealed it.
// public class SportsCar : Car
// {
//     public override void Start() { }  // compile error
// }
```

## Base Constructor Calls

A derived constructor runs the base constructor first. Use `: base(...)` to pick which base constructor runs and pass arguments to it.

```csharp
public class Person
{
    public string Name { get; }
    public Person(string name) => Name = name;
}

public class Employee : Person
{
    public string Role { get; }

    // base(name) runs first, then this constructor body.
    public Employee(string name, string role) : base(name) => Role = role;
}
```

If the base class has no parameterless constructor and you forget `: base(...)`, the code does not compile — C# will not guess the arguments.

## Runtime Dispatch Example: Shape Areas

```csharp
public abstract class Shape
{
    public abstract double Area();
}

public sealed class Circle : Shape
{
    public double Radius { get; }
    public Circle(double radius) => Radius = radius;
    public override double Area() => Math.PI * Radius * Radius;
}

public sealed class Rectangle : Shape
{
    public double Width { get; }
    public double Height { get; }
    public Rectangle(double width, double height) => (Width, Height) = (width, height);
    public override double Area() => Width * Height;
}

// One method handles every shape. The runtime picks the right Area().
double TotalArea(IEnumerable<Shape> shapes)
{
    double total = 0;
    foreach (var shape in shapes)
        total += shape.Area();   // virtual dispatch: Circle.Area or Rectangle.Area
    return total;
}

var shapes = new Shape[] { new Circle(3), new Rectangle(4, 5), new Circle(1) };
Console.WriteLine(TotalArea(shapes));  // 28.27 + 20 + 3.14 = 51.41
```

`TotalArea` never mentions `Circle` or `Rectangle`. Adding a `Triangle` later requires no change to it — that is polymorphism paying off.

## When to Prefer Composition

Inheritance is a strong commitment: a derived class is permanently tied to its base's implementation, and a change to the base ripples to every subclass. Prefer composition ("has-a") over inheritance ("is-a") when:

- The relationship is really "uses" or "has", not "is" — a `Car` **has** an `Engine`, it is not an engine.
- You need behaviour from two sources — C# has single class inheritance, so the second source must come via composition or interfaces.
- The subclass would ignore or override most of the base behaviour — a sign the abstraction is wrong.
- You want to change behaviour at runtime — swapping a composed strategy object is trivial; swapping a base class is impossible.

```csharp
// Composition: behaviour injected, swappable, testable.
public interface IEngine { void Start(); }

public sealed class Car
{
    private readonly IEngine _engine;
    public Car(IEngine engine) => _engine = engine;
    public void Start() => _engine.Start();
}
```

## Key Takeaways

- Inheritance models IS-A: a derived class reuses its base's members and can add or replace behaviour.
- `override` replaces a virtual method for all callers; `new` only hides it when viewed through the derived type.
- `virtual` supplies a default implementation; `abstract` supplies none and forces derived classes to implement it.
- `sealed override` locks an implementation so deeper subclasses cannot change it again.
- Derived constructors run the base constructor first; use `: base(...)` to pass arguments to it.
- Polymorphism lets one method work with any derived type, with the runtime dispatching to the right implementation.
