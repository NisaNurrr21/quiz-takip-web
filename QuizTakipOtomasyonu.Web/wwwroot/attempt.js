const $ = id => document.getElementById(id);
const { questions, secondsLeft } = JSON.parse($('attempt').textContent);
const letters = ['A', 'B', 'C', 'D'];
const endsAt = Date.now() + secondsLeft * 1000;
let index = 0;
let sending = false;

function show() {
  const q = questions[index];
  $('question').textContent = q.text;
  $('counter').textContent = `Soru ${index + 1} / ${questions.length}`;
  $('prev').disabled = index === 0;
  $('next').textContent = index === questions.length - 1 ? 'Bitir' : 'Sonraki →';
  $('feedback').textContent = !q.selected ? 'Doğru cevabı işaretleyin. İlk cevabınız geçerlidir.'
    : q.selected === q.correct ? 'Doğru!' : `Yanlış. Doğru cevap: ${q.correct}`;
  $('options').replaceChildren(...q.options.map((text, i) => {
    const button = document.createElement('button');
    const letter = letters[i];
    button.type = 'button';
    button.disabled = Boolean(q.selected);
    if (q.selected && letter === q.correct) button.className = 'right';
    else if (letter === q.selected) button.className = 'wrong';
    const key = document.createElement('b');
    key.textContent = letter;
    button.append(key, text);
    button.addEventListener('click', () => answer(q, letter));
    return button;
  }));
}

async function answer(q, letter) {
  if (sending || q.selected) return;
  sending = true;
  try {
    const body = new FormData($('finish')); // istek doğrulama anahtarını taşır
    body.set('questionId', q.id);
    body.set('option', letter);
    const response = await fetch('?handler=Answer', { method: 'POST', body });
    if (!response.ok) throw new Error(response.status);
    q.correct = (await response.json()).correct;
    q.selected = letter;
    show();
  } catch {
    $('feedback').textContent = 'Cevap kaydedilemedi. Tekrar deneyin.';
  } finally {
    sending = false;
  }
}

function tick() {
  const left = Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
  $('timer').textContent = `${String(Math.floor(left / 60)).padStart(2, '0')}:${String(left % 60).padStart(2, '0')}`;
  $('timer').classList.toggle('late', left < 60);
  if (left === 0) {
    clearInterval(timer);
    $('finish').submit();
  }
}

function confirmFinish() {
  const blank = questions.filter(q => !q.selected).length;
  return blank === 0 || confirm(`${blank} soru boş. Quiz bitirilsin mi?`);
}

$('prev').addEventListener('click', () => { index--; show(); });
$('next').addEventListener('click', () => {
  if (index < questions.length - 1) { index++; show(); } else $('finish').requestSubmit();
});
$('finish').addEventListener('submit', e => { if (!confirmFinish()) e.preventDefault(); });

const timer = setInterval(tick, 500);
show();
tick();
