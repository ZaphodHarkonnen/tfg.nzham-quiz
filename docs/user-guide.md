# NZART Quiz — User Guide

This guide explains how to use the NZART Amateur Radio Quiz. It is written for
people who are comfortable using a normal desktop program on their computer.

---

## What this program does

This program helps you practise for the New Zealand amateur radio exam.

It shows you one question at a time. Each question has four possible answers.
You pick the answer you think is right, and the program tells you if you were
right or wrong. If you were wrong, it shows you the correct answer so you can
learn from it.

The program also keeps track of how well you are doing, so you can see which
questions you find hard and which ones you already know well.

![The quiz screen showing a question, four lettered answers, and buttons to skip or continue](images/quiz-question.png)

---

## Starting the program

Open the program the same way you open any other app on your computer. If it was
installed for you, it will be in your list of applications. Look for the name
**NZART Amateur Radio Quiz**.

You can also download it yourself from its releases page. It comes ready to run
and never asks for an administrator password: on Linux you can use the AppImage
or the portable archive, or put it in your own home folder, and on Windows the
portable zip needs no installer at all.

When the program opens, it shows the quiz screen straight away, with a question
ready to answer.

---

## Answering a question

At the top of the question you will see the topic it belongs to, such as
*Regulations* or *Antennas*. A topic is just a group of questions about the same
part of the subject. Below that is the question itself, and then the four
answers.

There are two ways to answer:

- **Click an answer** with your mouse, or
- **Press a key** on your keyboard: the letter shown next to each answer, or the
  matching number. If you think the third answer is correct, press **c** or
  **3**. This is quicker than using the mouse once you get used to it.

The four answers are labelled a, b, c and d on the screen.

Some questions show a picture, such as a drawing of a circuit or an antenna.
Look at the picture before you choose your answer. If you use a screen reader,
each picture is described for you.

![A question that includes a block diagram of an HF station](images/quiz-figure-question.png)

As soon as you answer, you cannot change your choice. This is so that the score
at the end is honest about what you really knew.

---

## What happens after you answer

When you answer, the program tells you straight away whether you were right.

- If you were **right**, it shows a green tick and the correct answer.
- If you were **wrong**, it shows a red cross, tells you that you were wrong,
  and shows you the correct answer.

![A correct answer, shown with a green tick and the correct answer named](images/quiz-answer-correct.png)

![A wrong answer, shown with a red cross and the correct answer named](images/quiz-answer-wrong.png)

Just below that, the program tells you how you have done on **this question** in
the past. For example, it might say that you have got it right twice and wrong
once. This helps you spot the questions you keep getting wrong.

To move on to the next question, press the **Enter** key, press the **Space**
bar, or click the **Next question** button.

---

## Skipping a question you do not know

If you do not know the answer to a question, you can skip it instead of guessing.

To skip, press the **S** key, or click the **Skip this question** button.

When you skip a question:

- The program shows you the correct answer, so you still learn something.
- It does **not** count as a wrong answer. It will not lower your score.
- It is remembered as a question you have seen, so the program knows you have
  come across it.

Use the **S** key when you honestly do not know the answer. That way, the score
you see later truly shows what you have learned.

![A skipped question, showing the correct answer in a message underneath](images/quiz-skipped.png)

---

## Moving between questions

You can move to the next question in these ways:

- Press the **S** key to skip and move on.
- After answering, press **Enter** or **Space**.
- After answering, click the **Next question** button.

The program will not show you the same question twice in a row.

---

## Keyboard shortcuts at a glance

| Key | What it does |
| --- | --- |
| **a**, **b**, **c**, **d** | Choose the answer with that letter |
| **1**, **2**, **3**, **4** | Choose the answer with that number (on the top row or the number pad) |
| **S** | Skip the current question and show the correct answer |
| **Enter** or **Space** | Go to the next question (after you have answered or skipped) |
| **Alt+P** | Go to the practice screen |
| **Alt+E** | Go to the practice exam screen |
| **Alt+S** | Go to the statistics screen |

You can also do everything with the mouse if you prefer.

If you use a **screen reader**, the program reads out the question, each answer,
and whether you were right or wrong. When a question has a picture, the picture
is described for you. When a small window asks you to confirm something, press
**Enter** to accept the safe choice (such as *Cancel*) or **Escape** to close it.

---

## Taking a practice exam

The everyday practice described above shows you questions one at a time and
tells you straight away if you were right. A **practice exam** is different: it
is a fixed set of 60 questions, like the real exam, and it does not show any
answers until you have finished.

To start one, click **Practice exam** at the top of the window. The first screen
explains the rules and has a **Start exam** button.

![The practice exam start screen, explaining the rules](images/exam-start.png)

During the exam you see one question at a time. The heading shows which question
you are on, such as "Question 12 of 60".

![A practice exam question, showing the question number and the four answers](images/exam-question.png)

- To answer, click an answer or press its letter or number key.
- Use **Next** and **Previous** to move between questions.
- You can change an answer as often as you like, and **Clear answer** removes the
  one you chose. Nothing is marked right or wrong yet.
- When you are ready, click **Submit exam**. If any questions are still blank,
  the program checks that you meant to leave them.

You need **40 correct answers out of 60** to pass.

After you submit, the program shows your score and a **Review** of every
question, with your answer and the correct one, so you can see where you went
wrong. From there you can **Retry this exam** (the same questions), **New exam**
(a fresh set), or **Return to practice**.

Your exam answers also count towards your overall statistics, and each exam you
finish is added to the history on the **Statistics** screen.

---

## Focusing on one topic

Above the question there is a strip of controls that let you choose which
questions you see. This is useful when you want to practise one part of the
subject at a time.

- **Focus** lets you pick a single topic, such as only asking questions about
  *Safety*. Choose **All topics** to go back to everything.
- **Unseen questions only** shows only the questions you have not answered or
  skipped yet. This is a good way to work through the whole question bank
  without repeating questions.
- After changing these, click **Apply filter** to use your choice.
- Click **Reset filters** to go back to seeing all questions.

The program tells you how many questions match what you have chosen, so you know
how much there is to work through.

---

## Looking at your statistics

Click **Statistics** at the top of the window to see how you are doing.

At the top you will see a short summary:

- How many questions you have **answered**.
- How many you got **right** and how many you got **wrong**.
- How many you **skipped**.
- How many different questions you have seen, out of all the questions available.
- Your **success rate**, which is the share of answered questions you got right.
  A skipped question does not count here, because you did not answer it.

Below the summary there are three tabs.

- **By question** shows every question, with how many times you got it right,
  wrong, and skipped, plus your success rate for that question. Use this to spot
  the questions that need more work.
- **By topic** adds up the same information for each topic, so you can see which
  parts of the subject you are strongest and weakest in.
- **Practice exams** lists each practice exam you have finished, with the score,
  the percentage, how long it took, and whether it was a pass.

![The Statistics screen showing a summary and a table of results for each topic](images/statistics-by-topic.png)

Click **Practice**, **Practice exam** or **Statistics** at the top to swap
between the screens at any time.

---

## Clearing your statistics

If you want to start over with a clean record, open the **Statistics** screen and
click **Reset all statistics**. The program will ask you to confirm, because this
cannot be undone. When you confirm, all your past results are removed.

---

## Where your results are kept

Your results are saved on your own computer, in your personal data folder. They
are not sent anywhere over the internet. Nothing about your practice is shared
with anyone.

Because they are saved, you can close the program and open it again later
without losing your progress.

---

## A few words used in this guide

- **Topic** — a group of questions about the same part of the subject, such as
  *Regulations* or *Propagation*.
- **Question bank** — the full set of questions the program can ask.
- **Success rate** — the share of the questions you answered that you got right.
  Skipped questions are left out of this number.
- **Filter** — a rule that controls which questions the program shows you.
