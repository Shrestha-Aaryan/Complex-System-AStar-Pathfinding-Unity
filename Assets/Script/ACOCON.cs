using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ACOCON
{
    private float defaultPheromone = 1.0f;
    public float DefaultPheromone
    {
        get { return defaultPheromone; }
    }
    private float Alpha;
    private float Beta;
    private float Q;
    private float EvaporationFactor = 1f;
    private List<ACOAnt> Ants = new List<ACOAnt>();
    private List<ACOConnection> MyRoute = new List<ACOConnection>();

    public ACOCON(float alpha, float beta, float q)
    {
        Alpha = alpha;
        Beta = beta;
        Q = q;
    }

    public List<ACOConnection> ACO(int IterationThreshold, int numAnts,
    GameObject[] WaypointNodes, List<ACOConnection> Connections,
    GameObject StartNode, int MaxPathLength)
    {
        if (StartNode == null)
        {
            Debug.Log("No Start node.");
            return null;
        }

        GameObject currentNode;
        List<GameObject> VisitedNodes = new List<GameObject>();

        for (int i = 0; i < IterationThreshold; i++)
        {
            Ants.Clear();
            for (int i2 = 0; i2 < numAnts; i2++)
            {
                ACOAnt aAnt = new ACOAnt();
                currentNode = WaypointNodes[Random.Range(0, WaypointNodes.Length)];
                aAnt.StartNode = currentNode;
                VisitedNodes.Clear();

                while (VisitedNodes.Count < WaypointNodes.Length)
                {
                    List<ACOConnection> ConnectionsFromNodeAndNotVisited =
                     AllConnectionsFromNodeAndNotVisited(currentNode, Connections, VisitedNodes);
                    float TotalPheromoneAndVisibility =
                     CalculateTotalPheromoneAndVisibility(ConnectionsFromNodeAndNotVisited);

                    foreach (ACOConnection aConnection in ConnectionsFromNodeAndNotVisited)
                    {
                        float PathProbability = (Mathf.Pow(aConnection.PheromoneLevel, Alpha) *
                         Mathf.Pow((1 / aConnection.Distance), Beta));
                        PathProbability = PathProbability / TotalPheromoneAndVisibility;
                        aConnection.PathProbability = PathProbability;
                    }

                    ACOConnection largestProbability = null;
                    if (ConnectionsFromNodeAndNotVisited.Count > 0)
                    {
                        largestProbability = ConnectionsFromNodeAndNotVisited[0];
                        for (int i3 = 1; i3 < ConnectionsFromNodeAndNotVisited.Count; i3++)
                        {
                            if (ConnectionsFromNodeAndNotVisited[i3].PathProbability >
                           largestProbability.PathProbability)
                            {
                                largestProbability = ConnectionsFromNodeAndNotVisited[i3];
                            }
                            else if (ConnectionsFromNodeAndNotVisited[i3].PathProbability ==
                            largestProbability.PathProbability)
                            {
                                if (ConnectionsFromNodeAndNotVisited[i3].Distance <
                               largestProbability.Distance)
                                {
                                    largestProbability = ConnectionsFromNodeAndNotVisited[i3];
                                }
                            }
                        }
                    }

                    VisitedNodes.Add(currentNode);
                    if (largestProbability != null)
                    {
                        currentNode = largestProbability.ToNode;
                        aAnt.AddTravelledConnection(largestProbability);
                        aAnt.AddAntTourLength(largestProbability.Distance);
                    }
                }

                foreach (ACOConnection aConnection in Connections)
                {
                    if (aConnection.FromNode.Equals(currentNode))
                    {
                        if (aConnection.ToNode.Equals(aAnt.StartNode))
                        {
                            aAnt.AddTravelledConnection(aConnection);
                            aAnt.AddAntTourLength(aConnection.Distance);
                        }
                    }
                }
                Ants.Add(aAnt);
            }

            List<ACOAnt> SortedAnts = Ants.OrderBy(x => x.AntTourLength).ToList();
            List<ACOAnt> BestAnts = SortedAnts.GetRange(0, 3);

            foreach (ACOConnection aConnection in Connections)
            {
                float Sum = 0;
                foreach (ACOAnt TmpAnt in BestAnts)
                {
                    List<ACOConnection> TmpAntConnections = TmpAnt.AntTravelledConnections;
                    foreach (ACOConnection tmpConnection in TmpAntConnections)
                    {
                        if (aConnection.Equals(tmpConnection))
                        {
                            Sum += Q / TmpAnt.AntTourLength;
                        }
                    }
                }
                float NewPheromoneLevel = (1 - EvaporationFactor) * aConnection.PheromoneLevel + Sum;
                aConnection.PheromoneLevel = NewPheromoneLevel;
                aConnection.PathProbability = 0;
            }
        }

        LogAnts();
        LogRoute(StartNode, MaxPathLength, WaypointNodes, Connections);
        LogConnections(Connections);
        MyRoute = GenerateRoute(StartNode, MaxPathLength, Connections);
        return MyRoute;
    }

    private List<ACOConnection> AllConnectionsFromNode(GameObject FromNode, List<ACOConnection>
   Connections)
    {
        List<ACOConnection> ConnectionsFromNode = new List<ACOConnection>();
        foreach (ACOConnection aConnection in Connections)
        {
            if (aConnection.FromNode == FromNode)
            {
                ConnectionsFromNode.Add(aConnection);
            }
        }
        return ConnectionsFromNode;
    }

    private List<ACOConnection> AllConnectionsFromNodeAndNotVisited
    (GameObject FromNode, List<ACOConnection> Connections, List<GameObject> VisitedList)
    {
        List<ACOConnection> ConnectionsFromNode = new List<ACOConnection>();
        foreach (ACOConnection aConnection in Connections)
        {
            if (aConnection.FromNode == FromNode)
            {
                if (!VisitedList.Contains(aConnection.ToNode))
                {
                    ConnectionsFromNode.Add(aConnection);
                }
            }
        }
        return ConnectionsFromNode;
    }

    private float CalculateTotalPheromoneAndVisibility(List<ACOConnection>
   ConnectionsFromNodeAndNotVisited)
    {
        float TotalPheromoneAndVisibility = 0;
        foreach (ACOConnection aConnection in ConnectionsFromNodeAndNotVisited)
        {
            TotalPheromoneAndVisibility +=
            (Mathf.Pow(aConnection.PheromoneLevel, Alpha) * Mathf.Pow((1 / aConnection.Distance),
           Beta));
        }
        return TotalPheromoneAndVisibility;
    }

    public List<ACOConnection> GenerateRoute(GameObject StartNode, int MaxPath, List<ACOConnection>
   Connections)
    {
        GameObject CurrentNode = StartNode;
        List<ACOConnection> Route = new List<ACOConnection>();
        ACOConnection HighestPheromoneConnection = null;
        int PathCount = 1;
        while (CurrentNode != null)
        {
            List<ACOConnection> AllFromConnections = AllConnectionsFromNode(CurrentNode, Connections);
            if (AllFromConnections.Count > 0)
            {
                HighestPheromoneConnection = AllFromConnections[0];
                foreach (ACOConnection aConnection in AllFromConnections)
                {
                    if (aConnection.PheromoneLevel > HighestPheromoneConnection.PheromoneLevel)
                    {
                        HighestPheromoneConnection = aConnection;
                    }
                }
                Route.Add(HighestPheromoneConnection);
                CurrentNode = HighestPheromoneConnection.ToNode;
            }
            else
            {
                CurrentNode = null;
            }

            if (CurrentNode.Equals(StartNode))
            {
                CurrentNode = null;
            }

            if (PathCount > MaxPath)
            {
                CurrentNode = null;
            }
            PathCount++;
        }
        return Route;
    }

    private void LogConnections(List<ACOConnection> Connections)
    {
        foreach (ACOConnection aConnection in Connections)
        {
            Debug.Log(">" + aConnection.FromNode.name + " | ---> " +
            aConnection.ToNode.name + " = " + aConnection.PheromoneLevel);
        }
    }

    private void LogRoute(GameObject StartNode, int MaxPath,
    GameObject[] WaypointNodes, List<ACOConnection> Connections)
    {
        GameObject CurrentNode = null;
        foreach (GameObject GameObjectNode in WaypointNodes)
        {
            if (GameObjectNode.Equals(StartNode))
            {
                CurrentNode = GameObjectNode;
            }
        }
        ACOConnection HighestPheromoneConnection = null;
        string Output = "Route (Q: " + Q + ", Alpha: " + Alpha + ", Beta: " +
        Beta + ", EvaporationFactor: " +
        EvaporationFactor + ", DefaultPheromone: " + DefaultPheromone + "):\n";
        int PathCount = 1;
        while (CurrentNode != null)
        {
            List<ACOConnection> AllFromConnections = AllConnectionsFromNode(CurrentNode, Connections);
            if (AllFromConnections.Count > 0)
            {
                HighestPheromoneConnection = AllFromConnections[0];
                foreach (ACOConnection aConnection in AllFromConnections)
                {
                    if (aConnection.PheromoneLevel > HighestPheromoneConnection.PheromoneLevel)
                    {
                        HighestPheromoneConnection = aConnection;
                    }
                }
                CurrentNode = HighestPheromoneConnection.ToNode;
                Output += "| FROM: " + HighestPheromoneConnection.FromNode.name + ", TO: " +
                HighestPheromoneConnection.ToNode.name +
               " (Pheromone Level: " + HighestPheromoneConnection.PheromoneLevel + ") | \n";
            }
            else
            {
                CurrentNode = null;
            }

            if (CurrentNode.Equals(StartNode))
            {
                CurrentNode = null;
                Output += "HOME (Total Nodes:" + WaypointNodes.Length +
                ", Nodes in Route: " + PathCount + ").\n";
            }

            if (PathCount > MaxPath)
            {
                CurrentNode = null;
                Output += "MAX PATH (Total Nodes:" + WaypointNodes.Length +
                ", Nodes in Route: " + PathCount + ").\n";
            }
            PathCount++;
        }
        Debug.Log(Output);
    }

    private void LogAnts()
    {
        string Output = " Last Ant Tour Info (Q: " + Q + ", Alpha: " + Alpha + ", Beta: " + Beta + ",EvaporationFactor: " +
    EvaporationFactor + ", DefaultPheromone: " + DefaultPheromone +
"):\n";
        for (int i = 0; i < Ants.Count; i++)
        {
            Output += "Ant " + i + " - Start Node: " + Ants[i].StartNode.name +
            " | Tour Length: " + Ants[i].AntTourLength + "\n";
        }
        Debug.Log(Output);
    }
}
