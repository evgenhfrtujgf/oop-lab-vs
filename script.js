// Получаем элементы настроек
const customerIntervalInput = document.getElementById("customerInterval");
const cookingIntervalInput = document.getElementById("cookingInterval");
const decisionTimeInput = document.getElementById("decisionTime");
const orderTakerCountInput = document.getElementById("orderTakerCount");
const cookCountInput = document.getElementById("cookCount");

// Кнопки
const startButton = document.getElementById("startButton");
const stopButton = document.getElementById("stopButton");
const message = document.getElementById("message");

// Информационные элементы
const customerCountElement = document.getElementById("customerCount");
const currentOrderElement = document.getElementById("currentOrder");
const cookingOrderElement = document.getElementById("cookingOrder");
const kitchenQueueElement = document.getElementById("kitchenQueue");
const readyOrderElement = document.getElementById("readyOrder");
const servingCountElement = document.getElementById("servingCount");

// Области визуализации
const customerVisual = document.getElementById("customerVisual");
const orderVisual = document.getElementById("orderVisual");
const kitchenVisual = document.getElementById("kitchenVisual");
const pickupVisual = document.getElementById("pickupVisual");
const diningVisual = document.getElementById("diningVisual");

const eventLog = document.getElementById("eventLog");

// Состояние симуляции
let isRunning = false;
let simulationId = 0;

// Счётчики
let nextOrderNumber = 1;
let nextCustomerId = 1;
let completedOrders = 0;

// Очереди
let customersQueue = [];
let kitchenQueue = [];
let servingQueue = [];

// Активные сотрудники
let activeOrders = new Map();
let activeCooks = new Map();
let busyOrderTakers = new Set();

// Завершённые заказы
let completedOrderNumbers = [];

// Таймер появления покупателей
let customerTimer = null;


// Ожидание заданного времени
function sleep(time) {
    return new Promise(resolve => setTimeout(resolve, time));
}


// Проверка, работает ли текущая симуляция
function isCurrentSimulation(id) {
    return isRunning && simulationId === id;
}


// Запись событий
function logEvent(text) {
    const time = new Date().toLocaleTimeString();

    if (eventLog.textContent === "Симуляция ещё не запущена.") {
        eventLog.textContent = "";
    }

    eventLog.textContent =
        `[${time}] ${text}\n` + eventLog.textContent;
}


// Создание заказа с двумя Promise
function createOrderTicket(orderNumber) {
    let resolveCooked;
    let resolveServed;

    const cookedPromise = new Promise(resolve => {
        resolveCooked = resolve;
    });

    const servedPromise = new Promise(resolve => {
        resolveServed = resolve;
    });

    return {
        orderNumber,
        cookedPromise,
        servedPromise,
        resolveCooked,
        resolveServed
    };
}


// Создание покупателя
function createCustomer(customerId) {
    let resolveOrder;

    const orderPromise = new Promise(resolve => {
        resolveOrder = resolve;
    });

    return {
        customerId,
        resolve: resolveOrder,
        orderPromise
    };
}


// Появление покупателя
function handleCustomerArrival(runId) {
    if (!isCurrentSimulation(runId)) {
        return;
    }

    const customerId = nextCustomerId++;
    const customer = createCustomer(customerId);

    logEvent(`Покупатель ${customerId} появился в ресторане.`);

    // После оформления заказа покупатель ждёт его готовности
    customer.orderPromise.then(async ticket => {
        await ticket.servedPromise;
    });

    assignCustomer(customer, runId);
}


// Назначение покупателя свободному сотруднику
function assignCustomer(customer, runId) {
    if (!isCurrentSimulation(runId)) {
        return;
    }

    const orderTakerCount = Number(orderTakerCountInput.value);

    // Ищем свободного сотрудника
    for (let workerId = 1; workerId <= orderTakerCount; workerId++) {
        if (!busyOrderTakers.has(workerId)) {
            serveCustomer(workerId, customer, runId);
            return;
        }
    }

    // Если все сотрудники заняты, покупатель ждёт
    customersQueue.push(customer);

    logEvent(
        `Покупатель ${customer.customerId} ожидает свободного сотрудника. ` +
        `Очередь: ${customersQueue.length}.`
    );

    updateInterface();
}


// Обслуживание покупателя сотрудником
async function serveCustomer(workerId, customer, runId) {
    if (!isCurrentSimulation(runId)) {
        return;
    }

    // Занимаем сотрудника
    busyOrderTakers.add(workerId);

    // Присваиваем номер заказа
    const orderNumber = nextOrderNumber++;

    activeOrders.set(workerId, orderNumber);

    updateInterface();

    logEvent(
        `Сотрудник ${workerId} начал обслуживать покупателя ${customer.customerId}.`
    );

    logEvent(
        `Покупатель ${customer.customerId} выбирает блюдо.`
    );

    // Время обслуживания равно времени выбора блюда
    const decisionTime = Number(decisionTimeInput.value);

    await sleep(decisionTime);

    if (!isCurrentSimulation(runId)) {
        return;
    }

    logEvent(
        `Покупатель ${customer.customerId} выбрал блюдо. Заказ №${orderNumber} оформлен.`
    );

    // Создаём билет заказа
    const ticket = createOrderTicket(orderNumber);

    // Передаём заказ на кухню
    kitchenQueue.push(ticket);

    // Сообщаем покупателю номер заказа
    customer.resolve(ticket);

    // Освобождаем сотрудника
    activeOrders.delete(workerId);
    busyOrderTakers.delete(workerId);

    logEvent(
        `Сотрудник ${workerId} передал заказ №${orderNumber} на кухню.`
    );

    updateInterface();

    // Если есть ожидающие покупатели, обслуживаем следующего
    if (customersQueue.length > 0) {
        const nextCustomer = customersQueue.shift();

        logEvent(
            `Покупатель ${nextCustomer.customerId} подошёл к свободному сотруднику ${workerId}.`
        );

        updateInterface();

        serveCustomer(workerId, nextCustomer, runId);
    }
}


// Работа повара
async function runCook(cookId, runId) {
    while (isCurrentSimulation(runId)) {

        // Если заказов нет, повар ждёт
        if (kitchenQueue.length === 0) {
            await sleep(100);
            continue;
        }

        // Забираем первый заказ из очереди
        const ticket = kitchenQueue.shift();

        activeCooks.set(cookId, ticket.orderNumber);

        logEvent(
            `Повар ${cookId} начал готовить заказ №${ticket.orderNumber}.`
        );

        updateInterface();

        // Время приготовления
        const cookingTime = Number(cookingIntervalInput.value);

        await sleep(cookingTime);

        if (!isCurrentSimulation(runId)) {
            return;
        }

        // Заказ готов
        ticket.resolveCooked();

        activeCooks.delete(cookId);

        // Передаём заказ в очередь выдачи
        servingQueue.push(ticket);

        logEvent(
            `Повар ${cookId} приготовил заказ №${ticket.orderNumber}.`
        );

        updateInterface();
    }
}


// Работа сотрудника, выдающего заказы
async function runServer(runId) {
    while (isCurrentSimulation(runId)) {

        // Если готовых заказов нет, ждём
        if (servingQueue.length === 0) {
            await sleep(100);
            continue;
        }

        // Забираем первый готовый заказ
        const ticket = servingQueue.shift();

        await ticket.cookedPromise;

        if (!isCurrentSimulation(runId)) {
            return;
        }

        readyOrderElement.textContent = `Заказ №${ticket.orderNumber}`;

        logEvent(
            `Сотрудник выдачи объявил заказ №${ticket.orderNumber}.`
        );

        updateInterface();

        // Покупатель забирает заказ
        await sleep(300);

        if (!isCurrentSimulation(runId)) {
            return;
        }

        ticket.resolveServed();

        completedOrders++;
        completedOrderNumbers.push(ticket.orderNumber);

        logEvent(
            `Покупатель забрал заказ №${ticket.orderNumber} и направился в обеденную зону.`
        );

        readyOrderElement.textContent = "Нет готовых заказов";

        updateInterface();
    }
}


// Запуск появления покупателей
function startCustomerArrivals(interval, runId) {
    customerTimer = setInterval(() => {
        handleCustomerArrival(runId);
    }, interval);
}


// Обновление интерфейса
function updateInterface() {

    // Очередь покупателей
    customerCountElement.textContent = customersQueue.length;

    // Текущие заказы у сотрудников
    const currentOrders = Array.from(activeOrders.values());

    currentOrderElement.textContent =
        currentOrders.length > 0
            ? currentOrders.map(number => `№${number}`).join(", ")
            : "Нет";

    // Заказы, которые готовят повара
    const cookingOrders = Array.from(activeCooks.values());

    cookingOrderElement.textContent =
        cookingOrders.length > 0
            ? cookingOrders.map(number => `№${number}`).join(", ")
            : "Нет";

    // Очередь кухни
    kitchenQueueElement.textContent =
        kitchenQueue.length > 0
            ? kitchenQueue.map(ticket => `№${ticket.orderNumber}`).join(", ")
            : "Пусто";

    // Очередь выдачи
    servingCountElement.textContent = servingQueue.length;

    // Визуализация покупателей
    customerVisual.textContent =
        customersQueue.length > 0
            ? customersQueue.map(customer =>
                `Покупатель ${customer.customerId}`
              ).join("\n")
            : "Нет ожидающих покупателей";

    // Визуализация сотрудников на кассе
    orderVisual.textContent =
        activeOrders.size > 0
            ? Array.from(activeOrders.entries()).map(([worker, order]) =>
                `Сотрудник ${worker}: заказ №${order}`
              ).join("\n")
            : "Все сотрудники свободны";

    // Визуализация кухни
    const cookInfo = Array.from(activeCooks.entries()).map(([cook, order]) =>
        `Повар ${cook}: готовит заказ №${order}`
    );

    const kitchenInfo = kitchenQueue.map(ticket =>
        `Заказ №${ticket.orderNumber} ожидает приготовления`
    );

    kitchenVisual.textContent =
        [...cookInfo, ...kitchenInfo].join("\n") || "Кухня свободна";

    // Визуализация готовых заказов
    pickupVisual.textContent =
        servingQueue.length > 0
            ? servingQueue.map(ticket =>
                `Заказ №${ticket.orderNumber}`
              ).join("\n")
            : "Нет заказов на выдачу";

    // Обеденная зона
    diningVisual.textContent =
        completedOrderNumbers.length > 0
            ? completedOrderNumbers.slice(-10).map(number =>
                `Заказ №${number} — забран`
              ).join("\n")
            : "Пока пусто";
}


// Проверка введённых настроек
function validateSettings() {
    const customerInterval = Number(customerIntervalInput.value);
    const cookingInterval = Number(cookingIntervalInput.value);
    const decisionTime = Number(decisionTimeInput.value);
    const orderTakerCount = Number(orderTakerCountInput.value);
    const cookCount = Number(cookCountInput.value);

    if (
        !Number.isInteger(customerInterval) ||
        customerInterval < 100
    ) {
        message.textContent =
            "Интервал появления покупателей должен быть не меньше 100 мс.";
        return false;
    }

    if (
        !Number.isInteger(cookingInterval) ||
        cookingInterval < 100
    ) {
        message.textContent =
            "Время приготовления должно быть не меньше 100 мс.";
        return false;
    }

    if (
        !Number.isInteger(decisionTime) ||
        decisionTime < 100
    ) {
        message.textContent =
            "Время выбора блюда должно быть не меньше 100 мс.";
        return false;
    }

    if (
        !Number.isInteger(orderTakerCount) ||
        orderTakerCount < 1 ||
        orderTakerCount > 20
    ) {
        message.textContent =
            "Количество сотрудников на кассе должно быть от 1 до 20.";
        return false;
    }

    if (
        !Number.isInteger(cookCount) ||
        cookCount < 1 ||
        cookCount > 20
    ) {
        message.textContent =
            "Количество поваров должно быть от 1 до 20.";
        return false;
    }

    message.textContent = "";

    return true;
}


// Запуск симуляции
function startSimulation() {
    if (isRunning) {
        return;
    }

    if (!validateSettings()) {
        return;
    }

    isRunning = true;
    simulationId++;

    const runId = simulationId;

    // Сбрасываем счётчики
    nextOrderNumber = 1;
    nextCustomerId = 1;
    completedOrders = 0;
    completedOrderNumbers = [];

    // Очищаем очереди
    customersQueue = [];
    kitchenQueue = [];
    servingQueue = [];

    // Очищаем сотрудников
    activeOrders.clear();
    activeCooks.clear();
    busyOrderTakers.clear();

    // Очищаем журнал
    eventLog.textContent = "";

    readyOrderElement.textContent = "Нет готовых заказов";

    // Блокируем настройки
    customerIntervalInput.disabled = true;
    cookingIntervalInput.disabled = true;
    decisionTimeInput.disabled = true;
    orderTakerCountInput.disabled = true;
    cookCountInput.disabled = true;

    startButton.disabled = true;
    stopButton.disabled = false;

    message.textContent = "Симуляция запущена.";

    logEvent("Симуляция запущена.");

    updateInterface();

    // Запускаем сотрудников, принимающих заказы
    const orderTakerCount = Number(orderTakerCountInput.value);

    // Запускаем поваров
    const cookCount = Number(cookCountInput.value);

    for (let i = 1; i <= cookCount; i++) {
        runCook(i, runId);
    }

    // Запускаем одного сотрудника выдачи
    runServer(runId);

    // Запускаем появление покупателей
    const customerInterval = Number(customerIntervalInput.value);

    startCustomerArrivals(customerInterval, runId);
}


// Остановка симуляции
function stopSimulation() {
    if (!isRunning) {
        return;
    }

    isRunning = false;
    simulationId++;

    // Останавливаем появление покупателей
    clearInterval(customerTimer);
    customerTimer = null;

    // Очищаем очереди
    customersQueue = [];
    kitchenQueue = [];
    servingQueue = [];

    // Очищаем активные процессы
    activeOrders.clear();
    activeCooks.clear();
    busyOrderTakers.clear();

    // Разблокируем настройки
    customerIntervalInput.disabled = false;
    cookingIntervalInput.disabled = false;
    decisionTimeInput.disabled = false;
    orderTakerCountInput.disabled = false;
    cookCountInput.disabled = false;

    startButton.disabled = false;
    stopButton.disabled = true;

    message.textContent = "Симуляция остановлена.";

    readyOrderElement.textContent = "Нет готовых заказов";

    logEvent("Симуляция остановлена.");

    updateInterface();
}


// Обработчики кнопок
startButton.addEventListener("click", startSimulation);
stopButton.addEventListener("click", stopSimulation);


// Начальное состояние
stopButton.disabled = true;

updateInterface();
