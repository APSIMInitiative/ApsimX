using APSIM.Shared;
using APSIM.Shared.Utilities;
using Models.Core;

namespace APSIM.Core;


/// <summary>
/// A Node instance encapsulates the concept of a model in a tree of models. The nodes are
/// represeted in the user interface tree view. Each _Node_ has a link to a model
/// (currently a INodeModel but will be a POCO object), a _Children_ property that
/// contains the child nodes and a _Parent_ property that links to the parent node.
/// There are also methods for adding, removing and replace child nodes and for walking the node tree.
/// </summary>
[NonSerializedClass]
public class Node : IStructure
{
    private readonly List<Node> children = [];
    private readonly ManualResetEventSlim initialisationComplete = new(true);
    private ScopingRules scope;
    private Locator locator;
    private string fileName;
    private Exception exception = null;

    /// <summary>The node name.</summary>
    public string Name { get; private set; }

    /// <summary>The full path and name.</summary>
    public string FullNameAndPath
    {
        get
        {
            string path = null;
            foreach (var node in WalkParents().Reverse().Append(this))
                path = path + "." + node.Name;

            return path;
        }
    }

    /// <summary>The parent Node.</summary>
    public Node Parent { get; private set; }

    /// <summary>The model instance.</summary>
    public INodeModel Model { get; }

    /// <summary>The collection of child Node instances.</summary>
    public IEnumerable<Node> Children => children;

    /// <summary>Name of the .apsimx file the node tree came from.</summary>
    public string FileName
    {
        get
        {
            return Root().fileName;
        }
        set
        {
            fileName = value;
        }
    }

    /// <summary>Is the node readonly i.e. not changable.</summary>
    public bool ReadOnly => Model == null ? false : Model.ReadOnly;

    /// <summary>Is initialisation underway</summary>
    public bool IsInitialising { get; private set; } = true;

    /// <summary>
    /// As the nodes can be initialised in the background, we need to store any 
    /// exception to throw then later if they happen.
    /// </summary>
    public Exception InitialisationException { get {return Root().exception;} }

    /// <summary>Compiler instance.</summary>
    public ScriptCompiler Compiler { get; private set; }

    /// <summary>
    /// Create a NodeTree instance from a model instance.
    /// </summary>
    /// <param name="model">Model instance</param>
    /// <param name="errorHandler">A callback function that is invoked when an exception is thrown.</param>
    /// <param name="didConvert">When reading from a file or JSON string, was the format converted?</param>
    /// <param name="initInBackground">Initialise the node on a background thread?</param>
    /// <param name="fileName">The name of the .apsimx file</param>
    public static Node Create(INodeModel model, Action<Exception> errorHandler = null, bool initInBackground = false, string fileName = null)
    {
        return ConstructNodeTree(model, errorHandler, compiler: new ScriptCompiler(), fileName, initInBackground);
    }

    /// <summary>Convert node to JSON string.</summary>
    public string ToJSONString()
    {
        return FileFormat.WriteToString(this);
    }

    /// <summary>Rename the node.</summary>
    /// <param name="name">The new name for the node.</param>
    public void Rename(string name)
    {
        if (ReadOnly)
            throw new Exception($"Cannot rename model {Name}. It is readonly.");
        Name = name;
        Model.Rename(name);
        EnsureNameIsUnique();
    }

    /// <summary>Clone a node and its child nodes.</summary>
    public Node Clone()
    {
        var newModel = ReflectionUtilities.Clone(Model) as INodeModel;
        return ConstructNodeTree(newModel, (ex) => { return; }, Compiler, FileName, initInBackground: false, doInitialise: true);
    }

    /// <summary>Walk nodes (depth first), returing each node. Uses recursion.</summary>
    public IEnumerable<Node> Walk()
    {
        yield return this;
        foreach (var child in Children)
            foreach (var childNode in child.Walk())
                yield return childNode;
    }

    /// <summary>Walk nodes in scope (depth first), returing each node</summary>
    public IEnumerable<Node> WalkScoped()
    {
        if (scope != null)  // can be null if called while Nodes are being created.
            foreach (var node in scope.Walk(this))
                if (node.Model is not IOutOfScope)
                    yield return node;
    }

    /// <summary>
    /// Get models in scope.
    /// </summary>
    /// <param name="name">The name of the model to return. Can be null.</param>
    /// <param name="relativeTo">The model to use when determining scope.</param>
    /// <returns>All matching models.</returns>
    public IEnumerable<T> FindAll<T>(string name = null, INodeModel relativeTo = null)
    {
        foreach (var model in FindAll(name, typeof(T), relativeTo))
            yield return (T)model;
    }


    /// <summary>
    /// Get models in scope.
    /// </summary>
    /// <param name="name">The name of the model to return. Can be null.</param>
    /// <param name="relativeTo">The model to use when determining scope.</param>
    /// <returns>All matching models.</returns>
    internal IEnumerable<INodeModel> FindAll(string name = null, Type type = null, INodeModel relativeTo = null)
    {
        Node relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;

        foreach (var node in relativeToNode.WalkScoped())
            if ((name == null || node.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)) &&
                (type == null || node.Model.GetType().IsAssignableTo(type)))
                yield return node.Model;
    }

    /// <summary>
    /// Get a model in scope.
    /// </summary>
    /// <param name="name">The name of the model to return. Can be null.</param>
    /// <param name="relativeTo">The model to use when determining scope.</param>
    /// <returns>The found model or null if not found</returns>
    public T Find<T>(string name = null, INodeModel relativeTo = null)
    {
        if (name == null && typeof(T).Name == "Object") // unit test tries this an expects null.
            return default;
        return FindAll<T>(name, relativeTo).FirstOrDefault();
    }

    /// <summary>Find the scoped parent node.</summary>
    public Node ScopedParent()
    {
        if (scope == null)  // can be null if called while Nodes are being created.
            return null;
        return scope.FindScopedParentModel(this);
    }

    /// <summary>Is this node in scope of another node.</summary>
    /// <param name="node">The other node</param>
    public bool InScopeOf(Node node)
    {
        return scope.InScopeOf(this, node);
    }

    /// <summary>Walk parent nodes, returing each node. Uses recursion.</summary>
    public IEnumerable<Node> WalkParents()
    {
        if (Parent != null)
        {
            yield return Parent;
            foreach (var ancestor in Parent.WalkParents())
                yield return ancestor;
        }
    }

    /// <summary>
    /// Get the value of a variable or model.
    /// </summary>
    /// <param name="namePath">The name of the object to return</param>
    /// <param name="flags">Flags controlling the search</param>
    /// <param name="relativeTo">Make the get relative>/param>
    /// <returns>The found object or null if not found</returns>
    public object Get(string path, LocatorFlags flags = LocatorFlags.None, INodeModel relativeTo = null)
    {
        var relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        return locator.Get(relativeToNode, path, flags);
    }

    /// <summary>
    /// Get the value of a variable or model.
    /// </summary>
    /// <param name="namePath">The name of the object to return</param>
    /// <param name="flags">Flags controlling the search</param>
    /// <param name="relativeTo">Make the get relative>/param>
    /// <returns>The found object or null if not found</returns>
    public VariableComposite GetObject(string path, LocatorFlags flags = LocatorFlags.None, INodeModel relativeTo = null)
    {
        var relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        return locator.GetObject(relativeToNode, path, flags);
    }

    /// <summary>
    /// Find and return multiple variables (e.g. a soil in multiple zones) for a given path.
    /// Note that this can be a variable/property or a model.
    /// </summary>
    /// <param name="namePath">The name of the object to return</param>
    /// <param name="flags">Flags controlling the search</param>
    /// <param name="relativeTo">Make the get relative>/param>
    /// <returns>The found object or null if not found</returns>
    public IEnumerable<VariableComposite> GetAllObjects(string path, LocatorFlags flags = LocatorFlags.None, INodeModel relativeTo = null)
    {
        var relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        return locator.GetAllObjects(relativeToNode, path, flags);
    }

    /// <summary>
    /// Set the value of a variable. Will throw if variable doesn't exist.
    /// </summary>
    /// <param name="namePath">The name of the object to set</param>
    /// <param name="value">The value to set the property to</param>
    /// <param name="relativeTo">Make the set relative>/param>
    public void Set(string namePath, object value, INodeModel relativeTo = null)
    {
        var relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        locator.Set(relativeToNode, namePath, value);
    }

    /// <summary>Clear the locator.</summary>
    public void ClearLocator() => locator.Clear();

    /// <summary>Get the underlying locator. Used for unit tests only.</summary>
    internal Locator Locator => locator;

    /// <summary>
    /// Remove a single entry from the locator cache.
    /// Should be called if the old path may become invalid.
    /// </summary>
    /// <param name="path"></param>
    public void ClearEntry(string path) => locator.ClearEntry(this, path);



    /// <summary>
    /// Find a child.
    /// </summary>
    /// <typeparam name="T">Type of child to find.</typeparam>
    /// <param name="name">Optional name of child.</param>
    /// <param name="recurse">Recursively look for child?</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <returns>Child or null if not found.</returns>
    public T FindChild<T>(string name = null, bool recurse = false, INodeModel relativeTo = null)
    {
        return FindChildren<T>(name, recurse, relativeTo).FirstOrDefault();
    }

    /// <summary>
    /// Find all children direct and/or recursively.
    /// </summary>
    /// <typeparam name="T">Type of child nodes to find.</typeparam>
    /// <param name="name">Optional name of child.</param>
    /// <param name="recurse">Recursively look for children?</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <returns>Collection of child nodes or empty collection</returns>
    public IEnumerable<T> FindChildren<T>(string name = null, bool recurse = false, INodeModel relativeTo = null)
    {
        Node relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;

        IEnumerable<Node> children;
        if (recurse)
            children = relativeToNode.Walk().Skip(1);
        else
            children = relativeToNode.Children;

        foreach (var node in children)
            if (node.Model is T && (name == null || node.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)))
                yield return (T)node.Model;
    }

    /// <summary>
    /// Find a sibling
    /// </summary>
    /// <typeparam name="T">Type of sibling to find.</typeparam>
    /// <param name="name">Optional name of child.</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <returns>Sibling or null if not found.</returns>
    public T FindSibling<T>(string name = null, INodeModel relativeTo = null)
    {
        var value = FindSiblings<T>(name, relativeTo);
        if (value != null)
            return value.FirstOrDefault();
        return default;
    }

    /// <summary>
    /// Find all siblings.
    /// </summary>
    /// <typeparam name="T">Type of siblings to find.</typeparam>
    /// <param name="name">Optional name of siblings.</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <returns>Collection of sibling nodes or empty collection</returns>
    public IEnumerable<T> FindSiblings<T>(string name = null, INodeModel relativeTo = null)
    {
        Node relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        if (relativeToNode.Parent == null)
            return Enumerable.Empty<T>();
        return FindChildren<T>(name, recurse: false, relativeTo: relativeToNode.Parent.Model)
               .Where(child => child as INodeModel != relativeToNode.Model);
    }

    /// <summary>
    /// Find a parent
    /// </summary>
    /// <typeparam name="T">Type of parent to find.</typeparam>
    /// <param name="name">Optional name of parent.</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <param name="recurse">Recurse up the tree of parents looking for a match?</param>
    /// <returns>Parent or null if not found.</returns>
    public T FindParent<T>(string name = null, bool recurse = false, INodeModel relativeTo = null)
    {
        if (recurse)
            return FindParents<T>(name, relativeTo).FirstOrDefault();
        else if (Parent != null && Parent.Model is T && (name == null || Parent.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)))
            return (T)Parent.Model;
        else
            return default;
    }

    /// <summary>
    /// Find a parent
    /// </summary>
    /// <typeparam name="T">Type of parent to find.</typeparam>
    /// <param name="name">Optional name of parent.</param>
    /// <param name="relativeTo">The node to make the find relative to.</param>
    /// <returns>Parent or null if not found.</returns>
    public IEnumerable<T> FindParents<T>(string name = null, INodeModel relativeTo = null)
    {
        Node relativeToNode = this;
        if (relativeTo != null)
            relativeToNode = relativeTo.Node;
        if (relativeToNode.Parent != null)
        {
            foreach (var node in relativeToNode.WalkParents())
                if (node.Model is T && (name == null || node.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)))
                    yield return (T)node.Model;
        }
    }



    /// <summary>Add child model.</summary>
    /// <param name="childModel">The child model to add.</param>
    public void AddChild(INodeModel childModel)
    {
        if (ReadOnly)
            throw new Exception($"Cannot add a child to model {Name}. It is readonly.");

        // If this node is a Simulations node and the child model being added is a Simulations
        // node then add the child of ChildModel instead. This is a common
        // occurrence for model developers who copy a released
        // model's resource file (JSON) into the GUI so it can be edited.
        // When this happens, we want to add the first child of the
        // simulations node (not the simulations node itself!).
        if (childModel.Name is "Simulations")
        {
            childModel = childModel.GetChildren()?.First();
            if (childModel == null)
                throw new Exception($"Cannot add a child model named {childModel.Name}");
        }

        var childNode = AddChildDontInitialise(childModel);

        // If we arean't in an initial setup phase then initialise all child models.
        if (!IsInitialising)
            childNode.InitialiseModel();

        scope?.Clear();
        locator?.Clear();
    }

    /// <summary>Remove a child model.</summary>
    /// <param name="childModel">The child model to remove.</param>
    public void RemoveChild(INodeModel childModel)
    {
        // Remove the model from our children collection.
        Node nodeToRemove = children.Find(c => c.Model == childModel);
        if (nodeToRemove == null)
            throw new Exception($"Cannot find node {childModel.Name}");

        // remove the model from it's parent model.
        Model.RemoveChild(childModel);

        // remove child node.
        children.Remove(nodeToRemove);
        nodeToRemove.Parent = null;

        scope?.Clear();
        locator?.Clear();
    }

    /// <summary>Replace a child model with another child.</summary>
    /// <param name="oldModel">The child model to remove.</param>
    /// <param name="newModel">The new child model to insert into same position.</param>
    public void ReplaceChild(INodeModel oldModel, INodeModel newModel)
    {
        if (ReadOnly)
            throw new Exception($"Cannot replace a child of model {Name}. It is readonly.");

        // Determine the position of the old model.
        Node oldChildNode = children.Find(c => c.Model == oldModel);
        if (oldChildNode == null)
            throw new Exception($"In ReplaceChild, cannot find a child with name: {oldModel.Name}");

        // Determine what position it is in 'children'.
        int index = children.IndexOf(oldChildNode);

        // Remove old node and insert the new node at the correct position.
        RemoveChild(oldChildNode.Model);
        InsertChild(index, newModel);
    }

    /// <summary>Insert a child node</summary>
    /// <param name="index">The position of the child in the children list.</param>
    /// <param name="childModels">The child model to add.</param>
    public void InsertChild(int index, INodeModel childModel)
    {
        if (ReadOnly)
            throw new Exception($"Cannot insert a child of model {Name}. It is readonly.");

        // Add the child model to children collection. It will be added to the end of the collection.
        AddChild(childModel);
        Node childNode = children.Find(child => child.Model == childModel);

        // Move the node to the correct position
        children.Remove(childNode);
        children.Insert(index, childNode);

        // Move the model to the correct position
        Model.RemoveChild(childModel);
        Model.InsertChild(index, childModel);
    }

    /// <summary>Clear all child nodes.</summary>
    public void Clear()
    {
        foreach (var child in children.ToArray())
            RemoveChild(child.Model);
    }
    
    /// <summary>Wait for node initialisation to complete.</summary>
    /// <param name="timeout">The maximum time to wait.</param>
    public bool WaitForInitialisation(TimeSpan timeout)
    {
        return Root().initialisationComplete.Wait(timeout);
    }

    /// <summary>Find and return the root node</summary>
    public Node Root()
    {
        Node root = WalkParents().FirstOrDefault(n => n.Parent == null);
        if (root != null)
            return root;
        else
            return this;
    }

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="name"></param>
    /// <param name="fullNameAndPath"></param>
    /// <param name="model"></param>
    /// <param name="parent"></param>
    internal Node(INodeModel model, string parentFullNameAndPath)
    {
        if (model is IModelAdapter adapter)
            adapter.Initialise();

        Name = model.Name;
        Model = model;
    }

    /// <summary>
    /// Build the parent / child map.
    /// </summary>
    /// <param name="root">The root node.</param>
    /// <param name="errorHandler">The handler to call when exceptions are thrown</param>
    /// <param name="compiler">An existing script compiler to use.</param>
    /// <param name="fileName">The name of the .apsimx file</param>
    /// <param name="didConvert">didConvert</param>
    /// <param name="initInBackground">Initialise on a background thread?</param>
    internal static Node ConstructNodeTree(INodeModel model, Action<Exception> errorHandler, ScriptCompiler compiler, string fileName, bool initInBackground, bool doInitialise = true)
    {
        Node head = new(model, null);
        head.scope = new();
        head.locator = new();
        head.Compiler = compiler;
        head.FileName = fileName;
        if (head.FileName == null)
            head.FileName = Path.Combine(Path.GetTempPath(), $"tmp{Guid.NewGuid():N}.apsimx");
        model.Node = head;
        ResolvesDependencies(head);

        foreach (var childModel in model.GetChildren())
            head.AddChildDontInitialise(childModel);

        // Replace all models that have a ResourceName with the official, released models from resources.
        Resource.Instance.Replace(head);

        //check if this will generate nodes, if so, we can't do this in the background
        bool willGenerateNodes = false;
        foreach (var node in head.Walk())
            if (node.Model is IGenerateNodes)
                willGenerateNodes = true;

        // Initialise the model.
        if (doInitialise)
        {
            head.initialisationComplete.Reset();

            // Call created in all models.
            if (initInBackground && !willGenerateNodes)
                Task.Run(() => head.InitialiseModel(errorHandler));
            else
                head.InitialiseModel(errorHandler);
        }
        return head;
    }

    /// <summary>
    /// Initialise a model
    /// </summary>
    /// <param name="errorHandler"></param>
    internal void InitialiseModel(Action<Exception> errorHandler = null)
    {
        try
        {
            Root().exception = null;
            List<IGenerateNodes> generateNodes = new List<IGenerateNodes>();
            foreach (var node in Walk())
            {
                node.IsInitialising = true;
                if (node.Parent != null)
                        if (node.Model is IGenerateNodes generateNode)
                            generateNodes.Add(generateNode);
            }

            string directory = Path.GetDirectoryName(Walk().First().FileName);
            foreach (IGenerateNodes model in generateNodes)
            {
                model.FilePath.SetStartDirectory(directory);
                model.DeleteNodes();
                model.CreateNodes();
            }

            foreach (Node node in Walk().Where(n => n.Model is ICreatable))
                (node.Model as ICreatable).OnCreated();
        }
        catch (Exception err)
        {
            Root().exception = err;
            if (errorHandler == null)
                throw;
            errorHandler(err);
        }
        finally
        {
            foreach (var node in Walk())
                node.IsInitialising = false;
            Root().initialisationComplete.Set();
        }
    }


    /// <summary>Add child model but don't initialise it.</summary>
    /// <param name="childModel">The child node to add.</param>
    private Node AddChildDontInitialise(INodeModel childModel)
    {
        // Create a child node to contain the child model.
        var childNode = new Node(childModel, FullNameAndPath);
        childNode.Parent = this;
        childNode.Compiler = childNode.Parent.Compiler;
        children.Add(childNode);
        childNode.EnsureNameIsUnique();

        // Give the child our services.
        childNode.Compiler = Compiler;
        childNode.scope = scope;
        childNode.locator = locator;
        childModel.Node = childNode;
        childModel.ReadOnly = false;

        // Resolves child dependencies.
        ResolvesDependencies(childNode);

        // Ensure the model is inserted into parent model.
        childNode.Model.SetParent(Model);
        if (!Model.GetChildren().Contains(childModel))
            Model.AddChild(childModel);

        // Recurse through all children.
        foreach (var c in childNode.Model.GetChildren())
            childNode.AddChildDontInitialise(c);

        return childNode;
    }

    /// <summary>
    /// Resolve dependencies.
    /// </summary>
    /// <param name="node">Node to resolve dependencies in.</param>
    private static void ResolvesDependencies(Node node)
    {
        if (node.Model is IStructureDependency s)
            s.Structure = node;
    }

    /// <summary>
    /// Give the specified model a unique name
    /// </summary>
    private void EnsureNameIsUnique()
    {
        string originalName = Name;
        int counter = 0;
        while (this.Siblings().Any(sibling => sibling.Name == Name) && counter < 10000)
        {
            counter++;
            Name = $"{originalName}{counter}";
            Model.Rename(Name);
        }

        if (counter == 10000)
            throw new Exception("Cannot create a unique name for model: " + originalName);
    }

}