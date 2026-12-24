// Silme onayı ve uzun süren isteklerde düğmeyi kilitleme
document.addEventListener('submit', e => {
  const form = e.target;
  if (form.dataset.confirm && !confirm(form.dataset.confirm)) return e.preventDefault();
  if (form.dataset.busy) {
    const button = form.querySelector('button.primary, button');
    button.textContent = form.dataset.busy;
    button.disabled = true;
  }
});

document.addEventListener('click', async e => {
  const toggle = e.target.closest('[data-toggle-password]');
  if (toggle) {
    const input = toggle.previousElementSibling;
    const show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    toggle.textContent = show ? 'Gizle' : 'Göster';
  }

  const copy = e.target.closest('[data-copy]');
  if (copy) {
    const label = copy.textContent;
    try {
      await navigator.clipboard.writeText(copy.dataset.copy);
      copy.textContent = 'Panoya kopyalandı';
    } catch {
      copy.textContent = 'Kopyalanamadı';
    }
    setTimeout(() => { copy.textContent = label; }, 2000);
  }
});

// Profil sayfası: kamera ile fotoğraf çekme
const cameraOpen = document.getElementById('camera-open');
if (cameraOpen) {
  const $ = id => document.getElementById(id);
  let stream;
  const close = () => {
    stream?.getTracks().forEach(t => t.stop());
    $('camera').hidden = true;
  };
  cameraOpen.addEventListener('click', async () => {
    $('camera-error').hidden = true;
    try {
      stream = await navigator.mediaDevices.getUserMedia({ video: true });
      $('camera-video').srcObject = stream;
      $('camera').hidden = false;
    } catch {
      $('camera-error').textContent = 'Kamera açılamadı. Tarayıcıdaki kamera iznini kontrol edin.';
      $('camera-error').hidden = false;
    }
  });
  $('camera-close').addEventListener('click', close);
  $('camera-take').addEventListener('click', () => {
    const video = $('camera-video');
    const canvas = document.createElement('canvas');
    canvas.width = 480;
    canvas.height = Math.round(480 * video.videoHeight / video.videoWidth) || 360;
    canvas.getContext('2d').drawImage(video, 0, 0, canvas.width, canvas.height);
    close();
    canvas.toBlob(blob => {
      const files = new DataTransfer();
      files.items.add(new File([blob], 'kamera.jpg', { type: 'image/jpeg' }));
      $('photo').files = files.files;
      $('photo-form').submit();
    }, 'image/jpeg', 0.9);
  });
}
