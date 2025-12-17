using System;
using System.Collections.Generic;
using System.Threading;

class OrderQueue
{
    private Queue<string> orders = new Queue<string>(); // shared queue of orders
    private int capacity;                               // max queue size
    private object lockObj = new object();               // monitor lock

    public OrderQueue(int capacity)
    {
        this.capacity = capacity;
    }

    // 🔹 Called by servers (producers)
    public void AddOrder(string order)
    {
        lock (lockObj)
        {
            // if queue full → wait until a cook removes one
            while (orders.Count >= capacity)
            {
                Console.WriteLine($"[Server] Queue full, waiting...");
                Monitor.Wait(lockObj);
            }

            orders.Enqueue(order);
            Console.WriteLine($"[Server] Added order: {order} (queue: {orders.Count}/{capacity})");

            // notify cooks waiting for new orders
            Monitor.PulseAll(lockObj);
        }
    }

    // 🔹 Called by cooks (consumers)
    public string TakeOrder()
    {
        lock (lockObj)
        {
            // if empty → wait until a server adds one
            while (orders.Count == 0)
            {
                Console.WriteLine($"[Cook] Queue empty, waiting...");
                Monitor.Wait(lockObj);
            }

            string order = orders.Dequeue();
            Console.WriteLine($"[Cook] Preparing order: {order} (queue: {orders.Count}/{capacity})");

            // notify servers waiting for free space
            Monitor.PulseAll(lockObj);

            return order;
        }
    }
}

class TP4_Restaurant
{
    static OrderQueue queue = new OrderQueue(3); // max 3 orders in queue
    static Random rnd = new Random();
    static bool running = true;

    // 🔹 Server thread: produces orders
    static void ServerJob(object id)
    {
        int sid = (int)id;
        int count = 1;
        while (running)
        {
            string order = $"Order#{sid}-{count++}";
            queue.AddOrder(order);
            Thread.Sleep(rnd.Next(500, 1200)); // simulate taking new order
        }
    }

    // 🔹 Cook thread: consumes orders
    static void CookJob(object id)
    {
        int cid = (int)id;
        while (running)
        {
            string order = queue.TakeOrder();
            Console.WriteLine($"[Cook {cid}] Cooking {order}...");
            Thread.Sleep(rnd.Next(800, 1500)); // simulate cooking time
            Console.WriteLine($"[Cook {cid}] Done {order}!");
        }
    }

    static void Main()
    {
        Console.WriteLine("🍽 Restaurant Simulation Started...\n");

        Thread[] servers = new Thread[2];
        Thread[] cooks = new Thread[2];

        for (int i = 0; i < servers.Length; i++)
        {
            servers[i] = new Thread(ServerJob);
            servers[i].Start(i + 1);
        }

        for (int i = 0; i < cooks.Length; i++)
        {
            cooks[i] = new Thread(CookJob);
            cooks[i].Start(i + 1);
        }

        // run for ~20 seconds
        Thread.Sleep(20000);
        running = false;

        Console.WriteLine("\n⏹ Simulation ended. Press any key to exit.");
    }
}